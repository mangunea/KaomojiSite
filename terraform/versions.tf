terraform {
  required_version = ">= 1.9"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 4.0"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.6"
    }
  }

  backend "azurerm" {
    resource_group_name  = "rg-kaomoji-tfstate"
    storage_account_name = "stkaomojitf30092"
    container_name       = "tfstate"
    key                  = "kaomoji.tfstate"
    use_azuread_auth     = true
  }
}