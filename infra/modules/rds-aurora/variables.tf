variable "name_prefix" { type = string }
variable "service_name" { type = string }
variable "environment" { type = string }
variable "isolated_subnet_ids" { type = list(string) }
variable "security_group_id" { type = string }
variable "db_name" { type = string }
variable "master_username" { type = string; default = "dbadmin" }
variable "min_acu" { type = number; default = 0.5 }
variable "max_acu" { type = number; default = 4.0 }
variable "tags" { type = map(string); default = {} }
