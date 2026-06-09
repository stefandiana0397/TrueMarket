resource "aws_db_subnet_group" "main" {
  name       = "${var.name_prefix}-${var.service_name}-db-subnet-group"
  subnet_ids = var.isolated_subnet_ids
  tags       = var.tags
}

resource "aws_rds_cluster_parameter_group" "main" {
  name   = "${var.name_prefix}-${var.service_name}-pg16-params"
  family = "aurora-postgresql16"

  parameter {
    name  = "shared_preload_libraries"
    value = "pg_stat_statements"
  }

  parameter {
    name  = "log_min_duration_statement"
    value = "1000"  # Log queries slower than 1 second
  }

  tags = var.tags
}

resource "random_password" "db" {
  length  = 24
  special = false
}

resource "aws_secretsmanager_secret" "db_credentials" {
  name                    = "${var.name_prefix}/${var.service_name}/db-credentials"
  recovery_window_in_days = 7
  tags                    = var.tags
}

resource "aws_secretsmanager_secret_version" "db_credentials" {
  secret_id = aws_secretsmanager_secret.db_credentials.id
  secret_string = jsonencode({
    host     = aws_rds_cluster.main.endpoint
    port     = 5432
    dbname   = var.db_name
    username = var.master_username
    password = random_password.db.result
  })

  depends_on = [aws_rds_cluster.main]
}

resource "aws_rds_cluster" "main" {
  cluster_identifier = "${var.name_prefix}-${var.service_name}"
  engine             = "aurora-postgresql"
  engine_mode        = "provisioned"
  engine_version     = "16.2"
  database_name      = var.db_name
  master_username    = var.master_username
  master_password    = random_password.db.result

  db_subnet_group_name            = aws_db_subnet_group.main.name
  vpc_security_group_ids          = [var.security_group_id]
  db_cluster_parameter_group_name = aws_rds_cluster_parameter_group.main.name

  serverlessv2_scaling_configuration {
    min_capacity = var.min_acu
    max_capacity = var.max_acu
  }

  storage_encrypted       = true
  deletion_protection     = var.environment == "prod"
  backup_retention_period = var.environment == "prod" ? 14 : 3
  preferred_backup_window = "03:00-04:00"
  skip_final_snapshot     = var.environment != "prod"
  final_snapshot_identifier = var.environment == "prod" ? "${var.name_prefix}-${var.service_name}-final" : null

  enabled_cloudwatch_logs_exports = ["postgresql"]

  tags = var.tags
}

resource "aws_rds_cluster_instance" "main" {
  count = var.environment == "prod" ? 2 : 1

  identifier         = "${var.name_prefix}-${var.service_name}-${count.index + 1}"
  cluster_identifier = aws_rds_cluster.main.id
  instance_class     = "db.serverless"
  engine             = aws_rds_cluster.main.engine
  engine_version     = aws_rds_cluster.main.engine_version

  performance_insights_enabled          = true
  performance_insights_retention_period = 7

  tags = var.tags
}
