resource "azurerm_resource_group" "main" {
  name     = "rg-${var.app_name}-prod"
  location = var.location

  tags = {
    project    = var.app_name
    managed_by = "terraform"
  }
}