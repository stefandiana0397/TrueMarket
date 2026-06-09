terraform {
  required_version = ">= 1.8.0"

  required_providers {
    aws    = { source = "hashicorp/aws", version = "~> 5.0" }
    random = { source = "hashicorp/random", version = "~> 3.6" }
  }

  backend "s3" {
    bucket         = "truemarketplace-terraform-state-prod"
    key            = "prod/terraform.tfstate"
    region         = "us-east-1"
    encrypt        = true
    dynamodb_table = "truemarketplace-tflock"
  }
}

provider "aws" {
  region = var.aws_region

  default_tags {
    tags = {
      Project     = "truemarketplace"
      Environment = "prod"
      ManagedBy   = "terraform"
      Owner       = "platform-team"
    }
  }
}

locals {
  name_prefix = "tm-prod"
  tags = {
    Project     = "truemarketplace"
    Environment = "prod"
  }
}

# ── VPC ───────────────────────────────────────────────────────────────────────

module "vpc" {
  source      = "../../modules/vpc"
  name_prefix = local.name_prefix
  vpc_cidr    = var.vpc_cidr
  enable_nat_gateway = true
  tags        = local.tags
}

# ── ECS Cluster ───────────────────────────────────────────────────────────────

resource "aws_ecs_cluster" "main" {
  name = "${local.name_prefix}-cluster"

  setting {
    name  = "containerInsights"
    value = "enabled"
  }

  tags = local.tags
}

resource "aws_ecs_cluster_capacity_providers" "main" {
  cluster_name       = aws_ecs_cluster.main.name
  capacity_providers = ["FARGATE", "FARGATE_SPOT"]

  default_capacity_provider_strategy {
    capacity_provider = "FARGATE"
    weight            = 1
    base              = 1
  }
}

# ── MSK ───────────────────────────────────────────────────────────────────────

module "msk" {
  source             = "../../modules/msk"
  name_prefix        = local.name_prefix
  environment        = "prod"
  private_subnet_ids = module.vpc.private_subnet_ids
  security_group_id  = module.vpc.msk_security_group_id
  tags               = local.tags
}

# ── Aurora PostgreSQL per service ─────────────────────────────────────────────

module "db_orders" {
  source              = "../../modules/rds-aurora"
  name_prefix         = local.name_prefix
  service_name        = "orders"
  environment         = "prod"
  isolated_subnet_ids = module.vpc.isolated_subnet_ids
  security_group_id   = module.vpc.rds_security_group_id
  db_name             = "orders"
  max_acu             = 8.0
  tags                = local.tags
}

module "db_catalog" {
  source              = "../../modules/rds-aurora"
  name_prefix         = local.name_prefix
  service_name        = "catalog"
  environment         = "prod"
  isolated_subnet_ids = module.vpc.isolated_subnet_ids
  security_group_id   = module.vpc.rds_security_group_id
  db_name             = "catalog"
  tags                = local.tags
}

module "db_payments" {
  source              = "../../modules/rds-aurora"
  name_prefix         = local.name_prefix
  service_name        = "payments"
  environment         = "prod"
  isolated_subnet_ids = module.vpc.isolated_subnet_ids
  security_group_id   = module.vpc.rds_security_group_id
  db_name             = "payments"
  tags                = local.tags
}

# ── Cognito ───────────────────────────────────────────────────────────────────

module "cognito" {
  source       = "../../modules/cognito"
  name_prefix  = local.name_prefix
  environment  = "prod"
  callback_urls = ["https://${var.domain_name}/auth/callback"]
  logout_urls   = ["https://${var.domain_name}"]
  tags         = local.tags
}

# ── ECS Services ──────────────────────────────────────────────────────────────

module "order_service" {
  source            = "../../modules/ecs-service"
  name_prefix       = local.name_prefix
  service_name      = "order-service"
  environment       = "prod"
  aws_region        = var.aws_region
  vpc_id            = module.vpc.vpc_id
  private_subnet_ids = module.vpc.private_subnet_ids
  security_group_ids = [module.vpc.ecs_tasks_security_group_id]
  ecs_cluster_id    = aws_ecs_cluster.main.id
  ecs_cluster_name  = aws_ecs_cluster.main.name
  cpu               = 512
  memory            = 1024
  desired_count     = 2
  max_capacity      = 10

  environment_variables = {
    ASPNETCORE_ENVIRONMENT = "Production"
    Kafka__BootstrapServers = module.msk.bootstrap_brokers_tls
    AWS__Region            = var.aws_region
  }

  secrets = {
    ConnectionStrings__DefaultConnection = module.db_orders.secret_arn
  }

  tags = local.tags
}

# ── CloudFront + Frontend ─────────────────────────────────────────────────────

module "cloudfront" {
  source              = "../../modules/cloudfront"
  name_prefix         = local.name_prefix
  environment         = "prod"
  domain_names        = [var.domain_name, "www.${var.domain_name}"]
  acm_certificate_arn = var.acm_certificate_arn
  tags                = local.tags
}

# ── API Gateway ───────────────────────────────────────────────────────────────

module "api_gateway" {
  source                = "../../modules/api-gateway"
  name_prefix           = local.name_prefix
  environment           = "prod"
  aws_region            = var.aws_region
  authorizer_lambda_arn = var.authorizer_lambda_arn
  order_service_url     = "http://${var.alb_dns_name}/order-service"
  tags                  = local.tags
}

# ── Monitoring ────────────────────────────────────────────────────────────────

module "monitoring" {
  source                = "../../modules/monitoring"
  name_prefix           = local.name_prefix
  environment           = "prod"
  aws_region            = var.aws_region
  ecs_cluster_name      = aws_ecs_cluster.main.name
  alb_name              = var.alb_name
  alert_email_addresses = var.alert_email_addresses
  tags                  = local.tags
}
