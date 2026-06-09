variable "name_prefix" { type = string }
variable "environment" { type = string }
variable "aws_region" { type = string }
variable "authorizer_lambda_arn" { type = string }
variable "order_service_url" { type = string }
variable "tags" { type = map(string); default = {} }
