resource "azurerm_resource_group" "main" {
  name     = "rg-${var.app_name}-prod"
  location = var.location

  tags = {
    project    = var.app_name
    managed_by = "terraform"
  }
}

# A random suffix keeps the SQL server name globally unique.
resource "random_string" "suffix" {
  length  = 5
  special = false
  upper   = false
}

# Generated admin password. It never appears in the repo; it lives only in
# Terraform's (private, remote) state and in the app's secret settings.
# Letters and digits only, so it can't break the connection string.
resource "random_password" "sql_admin" {
  length      = 40
  special     = false
  min_upper   = 1
  min_lower   = 1
  min_numeric = 1
}

resource "azurerm_mssql_server" "main" {
  name                         = "sql-${var.app_name}-${random_string.suffix.result}"
  resource_group_name          = azurerm_resource_group.main.name
  location                     = azurerm_resource_group.main.location
  version                      = "12.0"
  administrator_login          = "kaomojiadmin"
  administrator_login_password = random_password.sql_admin.result
  minimum_tls_version          = "1.2"

  tags = azurerm_resource_group.main.tags
}

# Created through the Azure API directly (azapi) because the azurerm provider
# doesn't yet support the free-offer settings. "AutoPause" pauses the database
# when the monthly free allowance runs out, instead of billing for overage.
resource "azapi_resource" "sql_database" {
  type      = "Microsoft.Sql/servers/databases@2023-08-01-preview"
  name      = "sqldb-${var.app_name}"
  parent_id = azurerm_mssql_server.main.id
  location  = azurerm_resource_group.main.location
  tags      = azurerm_resource_group.main.tags

  body = {
    sku = {
      name     = "GP_S_Gen5_2"
      tier     = "GeneralPurpose"
      family   = "Gen5"
      capacity = 2
    }
    properties = {
      autoPauseDelay                   = 60
      minCapacity                      = 0.5
      maxSizeBytes                     = 34359738368 # 32 GB
      zoneRedundant                    = false
      requestedBackupStorageRedundancy = "Local"
      useFreeLimit                     = true
      freeLimitExhaustionBehavior      = "AutoPause"
    }
  }
}

# Lets Azure-hosted services (like our container app) reach the server.
# Logins are still required. A private network setup would cost money.
resource "azurerm_mssql_firewall_rule" "allow_azure_services" {
  name             = "AllowAzureServices"
  server_id        = azurerm_mssql_server.main.id
  start_ip_address = "0.0.0.0"
  end_ip_address   = "0.0.0.0"
}

# Where the app's logs go. The daily cap keeps it inside the free allowance.
resource "azurerm_log_analytics_workspace" "main" {
  name                = "log-${var.app_name}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  sku                 = "PerGB2018"
  retention_in_days   = 30
  daily_quota_gb      = 0.1

  tags = azurerm_resource_group.main.tags
}

# The shared environment Container Apps run in (the pay-per-use "consumption" kind).
resource "azurerm_container_app_environment" "main" {
  name                       = "cae-${var.app_name}"
  location                   = azurerm_resource_group.main.location
  resource_group_name        = azurerm_resource_group.main.name
  log_analytics_workspace_id = azurerm_log_analytics_workspace.main.id

  tags = azurerm_resource_group.main.tags
}

locals {
  # The database connection string, assembled from the pieces Terraform already knows.
  # The password is generated, so nobody ever types it. Terraform treats it as sensitive.
  sql_connection_string = "Server=tcp:${azurerm_mssql_server.main.fully_qualified_domain_name},1433;Initial Catalog=${azapi_resource.sql_database.name};User ID=${azurerm_mssql_server.main.administrator_login};Password=${random_password.sql_admin.result};Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"
}

resource "azurerm_container_app" "web" {
  name                         = "ca-${var.app_name}-web"
  container_app_environment_id = azurerm_container_app_environment.main.id
  resource_group_name          = azurerm_resource_group.main.name
  revision_mode                = "Single"

  tags = azurerm_resource_group.main.tags

  # Stored as an encrypted secret and passed to the app as a setting.
  secret {
    name  = "sql-connection-string"
    value = local.sql_connection_string
  }

  ingress {
    external_enabled = true
    target_port      = 8080
    transport        = "auto"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }

  lifecycle {
    # The pipeline updates the image on every deploy. Don't let Terraform revert it.
    ignore_changes = [template[0].container[0].image]
  }

  template {
    # Scale to zero when idle: this is what keeps it inside the free allowance.
    # Max 1 copy: protects the free limits, and means only one copy runs migrations.
    min_replicas = 0
    max_replicas = 1

    container {
      name   = "web"
      image  = var.container_image
      cpu    = 0.25
      memory = "0.5Gi"

      env {
        name        = "ConnectionStrings__Default"
        secret_name = "sql-connection-string"
      }

      env {
        name  = "Database__Provider"
        value = "SqlServer"
      }

      # Tells the app to trust the platform's HTTPS proxy headers.
      env {
        name  = "ASPNETCORE_FORWARDEDHEADERS_ENABLED"
        value = "true"
      }

      # Gives the app time to start: it applies database migrations first,
      # and a sleeping serverless database can take about a minute to wake.
      startup_probe {
        transport               = "HTTP"
        port                    = 8080
        path                    = "/healthz"
        interval_seconds        = 30
        timeout                 = 5
        failure_count_threshold = 10
      }

      liveness_probe {
        transport               = "HTTP"
        port                    = 8080
        path                    = "/healthz"
        interval_seconds        = 30
        timeout                 = 5
        failure_count_threshold = 3
      }
    }
  }
}

data "azurerm_client_config" "current" {}

# The identity the pipeline signs in as. It has no password or key.
resource "azurerm_user_assigned_identity" "deploy" {
  name                = "id-${var.app_name}-deploy"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name

  tags = azurerm_resource_group.main.tags
}

# Azure will accept GitHub's sign-in proof only for this exact repo and branch.
resource "azurerm_federated_identity_credential" "github" {
  name                = "github-${var.github_branch}"
  resource_group_name = azurerm_resource_group.main.name
  parent_id           = azurerm_user_assigned_identity.deploy.id
  audience            = ["api://AzureADTokenExchange"]
  issuer              = "https://token.actions.githubusercontent.com"
  subject             = "repo:${var.github_oidc_repo}:ref:refs/heads/${var.github_branch}"
}

# What the identity may do: manage resources in this project's resource group only.
resource "azurerm_role_assignment" "deploy" {
  scope                = azurerm_resource_group.main.id
  role_definition_name = "Contributor"
  principal_id         = azurerm_user_assigned_identity.deploy.principal_id
}