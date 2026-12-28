variable "location" {
  description = "Azure region for all resources."
  type        = string
  default     = "canadacentral"
}

variable "app_name" {
  description = "Short name used to build resource names."
  type        = string
  default     = "kaomoji"
}