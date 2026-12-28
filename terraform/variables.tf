variable "location" {
  description = "Azure region for all resources."
  type        = string
  default     = "canadaeast"
}

variable "app_name" {
  description = "Short name used to build resource names."
  type        = string
  default     = "kaomoji"
}

variable "container_image" {
  description = "Full image reference for the web app."
  type        = string
  default     = "ghcr.io/mangunea/kaomojisite:latest"
}

variable "github_repo" {
  description = "GitHub repo allowed to deploy, as mangunea/KaomojiSite (exact capitalization)."
  type        = string
  default     = "mangunea/KaomojiSite"
}

variable "github_branch" {
  description = "Branch allowed to deploy."
  type        = string
  default     = "master"
}