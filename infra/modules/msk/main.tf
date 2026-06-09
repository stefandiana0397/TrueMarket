resource "aws_msk_configuration" "main" {
  name              = "${var.name_prefix}-msk-config"
  kafka_versions    = [var.kafka_version]
  server_properties = <<-EOT
    auto.create.topics.enable=false
    default.replication.factor=3
    min.insync.replicas=2
    num.io.threads=8
    num.network.threads=5
    num.partitions=3
    num.replica.fetchers=2
    socket.request.max.bytes=104857600
    unclean.leader.election.enable=false
    log.retention.hours=168
    log.retention.bytes=107374182400
    compression.type=producer
  EOT
}

resource "aws_msk_cluster" "main" {
  cluster_name           = "${var.name_prefix}-msk"
  kafka_version          = var.kafka_version
  number_of_broker_nodes = var.number_of_brokers

  broker_node_group_info {
    instance_type   = var.broker_instance_type
    client_subnets  = var.private_subnet_ids
    security_groups = [var.security_group_id]

    storage_info {
      ebs_storage_info {
        volume_size = var.broker_ebs_volume_size

        provisioned_throughput {
          enabled           = true
          volume_throughput = 250
        }
      }
    }
  }

  configuration_info {
    arn      = aws_msk_configuration.main.arn
    revision = aws_msk_configuration.main.latest_revision
  }

  client_authentication {
    sasl {
      iam = true
    }
    tls {
      certificate_authority_arns = []
    }
  }

  encryption_info {
    encryption_in_transit {
      client_broker = "TLS"
      in_cluster    = true
    }
  }

  logging_info {
    broker_logs {
      cloudwatch_logs {
        enabled   = true
        log_group = "/truemarketplace/msk/${var.environment}"
      }
      s3 {
        enabled = false
      }
    }
  }

  open_monitoring {
    prometheus {
      jmx_exporter {
        enabled_in_broker = true
      }
      node_exporter {
        enabled_in_broker = true
      }
    }
  }

  tags = var.tags
}

# ── Glue Schema Registry ──────────────────────────────────────────────────────

resource "aws_glue_registry" "main" {
  registry_name = "${var.name_prefix}-schema-registry"
  description   = "Schema registry for TrueMarketplace Kafka events"
  tags          = var.tags
}

resource "aws_glue_schema" "order_placed" {
  schema_name       = "order-placed"
  registry_arn      = aws_glue_registry.main.arn
  data_format       = "JSON"
  compatibility     = "BACKWARD"
  schema_definition = jsonencode({
    "$schema" = "http://json-schema.org/draft-07/schema#"
    type      = "object"
    required  = ["orderId", "buyerId", "totalAmount", "currency", "items", "placedAt"]
    properties = {
      orderId     = { type = "string", format = "uuid" }
      buyerId     = { type = "string", format = "uuid" }
      totalAmount = { type = "number" }
      currency    = { type = "string", minLength = 3, maxLength = 3 }
      items       = { type = "array" }
      placedAt    = { type = "string", format = "date-time" }
    }
  })
  tags = var.tags
}

resource "aws_cloudwatch_log_group" "msk" {
  name              = "/truemarketplace/msk/${var.environment}"
  retention_in_days = 30
  tags              = var.tags
}
