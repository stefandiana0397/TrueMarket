variable "name_prefix" { type = string }
variable "service_name" { type = string }
variable "environment" { type = string }
variable "aws_region" { type = string }
variable "vpc_id" { type = string }
variable "private_subnet_ids" { type = list(string) }
variable "security_group_ids" { type = list(string) }
variable "ecs_cluster_id" { type = string }
variable "ecs_cluster_name" { type = string }
variable "cpu" { type = number; default = 256 }
variable "memory" { type = number; default = 512 }
variable "container_port" { type = number; default = 8080 }
variable "desired_count" { type = number; default = 2 }
variable "min_capacity" { type = number; default = 1 }
variable "max_capacity" { type = number; default = 10 }
variable "image_tag" { type = string; default = "latest" }
variable "environment_variables" { type = map(string); default = {} }
variable "secrets" { type = map(string); default = {} }
variable "tags" { type = map(string); default = {} }
