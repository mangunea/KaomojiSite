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

variable "github_oidc_repo" {
  description = "The repo part of GitHub's OIDC subject: mangunea@181749377/KaomojiSite@1505143308 (exact capitalization)."
  type        = string
  default     = "mangunea@181749377/KaomojiSite@1505143308"
}

variable "github_branch" {
  description = "Branch allowed to deploy."
  type        = string
  default     = "master"
}