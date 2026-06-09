variable "name_prefix" { type = string }
variable "environment" { type = string }
variable "kafka_version" { type = string; default = "3.6.0" }
variable "number_of_brokers" { type = number; default = 3 }
variable "broker_instance_type" { type = string; default = "kafka.t3.small" }
variable "broker_ebs_volume_size" { type = number; default = 100 }
variable "private_subnet_ids" { type = list(string) }
variable "security_group_id" { type = string }
variable "tags" { type = map(string); default = {} }
