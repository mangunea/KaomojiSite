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