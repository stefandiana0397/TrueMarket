variable "name_prefix" { type = string }
variable "environment" { type = string }
variable "domain_names" { type = list(string); default = [] }
variable "acm_certificate_arn" { type = string; default = "" }
variable "tags" { type = map(string); default = {} }
