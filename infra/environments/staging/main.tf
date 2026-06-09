terraform {
  required_version = ">= 1.8.0"
  required_providers {
    aws    = { source = "hashicorp/aws", version = "~> 5.0" }
    random = { source = "hashicorp/random", version = "~> 3.6" }
  }
  backend "s3" {
    bucket         = "truemarketplace-terraform-state-staging"
    key            = "staging/terraform.tfstate"
    region         = "us-east-1"
    encrypt        = true
    dynamodb_table = "truemarketplace-tflock"
  }
}

provider "aws" {
  region = "us-east-1"
  default_tags {
    tags = {
      Project     = "truemarketplace"
      Environment = "staging"
      ManagedBy   = "terraform"
    }
  }
}

locals {
  name_prefix = "tm-staging"
  tags = { Project = "truemarketplace", Environment = "staging" }
}

module "vpc" {
  source             = "../../modules/vpc"
  name_prefix        = local.name_prefix
  vpc_cidr           = "10.1.0.0/16"
  enable_nat_gateway = false  # Use NAT instance for cost savings in staging
  tags               = local.tags
}

resource "aws_ecs_cluster" "main" {
  name = "${local.name_prefix}-cluster"
  setting { name = "containerInsights"; value = "disabled" }  # Reduce cost
  tags = local.tags
}

module "msk" {
  source               = "../../modules/msk"
  name_prefix          = local.name_prefix
  environment          = "staging"
  broker_instance_type = "kafka.t3.small"
  number_of_brokers    = 2
  private_subnet_ids   = module.vpc.private_subnet_ids
  security_group_id    = module.vpc.msk_security_group_id
  tags                 = local.tags
}

module "db_orders" {
  source              = "../../modules/rds-aurora"
  name_prefix         = local.name_prefix
  service_name        = "orders"
  environment         = "staging"
  isolated_subnet_ids = module.vpc.isolated_subnet_ids
  security_group_id   = module.vpc.rds_security_group_id
  db_name             = "orders"
  min_acu             = 0.5
  max_acu             = 2.0
  tags                = local.tags
}

module "cognito" {
  source        = "../../modules/cognito"
  name_prefix   = local.name_prefix
  environment   = "staging"
  callback_urls = ["https://staging.truemarketplace.com/auth/callback", "http://localhost:5173/auth/callback"]
  logout_urls   = ["https://staging.truemarketplace.com", "http://localhost:5173"]
  tags          = local.tags
}

module "cloudfront" {
  source      = "../../modules/cloudfront"
  name_prefix = local.name_prefix
  environment = "staging"
  tags        = local.tags
}
