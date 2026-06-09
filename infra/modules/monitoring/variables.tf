variable "name_prefix" { type = string }
variable "environment" { type = string }
variable "aws_region" { type = string }
variable "ecs_cluster_name" { type = string }
variable "alb_name" { type = string }
variable "alert_email_addresses" { type = list(string); default = [] }
variable "tags" { type = map(string); default = {} }
