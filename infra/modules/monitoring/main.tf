resource "aws_sns_topic" "alerts" {
  name = "${var.name_prefix}-alerts-${var.environment}"
  tags = var.tags
}

resource "aws_sns_topic_subscription" "email_alerts" {
  for_each = toset(var.alert_email_addresses)

  topic_arn = aws_sns_topic.alerts.arn
  protocol  = "email"
  endpoint  = each.value
}

# ── CloudWatch Alarms ─────────────────────────────────────────────────────────

locals {
  services = ["order-service", "catalog-service", "inventory-service", "payment-service",
    "fulfillment-service", "notification-service", "review-service", "identity-service", "analytics-service"]
}

resource "aws_cloudwatch_metric_alarm" "service_cpu_high" {
  for_each = toset(local.services)

  alarm_name          = "${var.name_prefix}-${each.value}-cpu-high-${var.environment}"
  comparison_operator = "GreaterThanThreshold"
  evaluation_periods  = 2
  metric_name         = "CPUUtilization"
  namespace           = "AWS/ECS"
  period              = 120
  statistic           = "Average"
  threshold           = 85
  alarm_description   = "CPU utilization exceeds 85% for ${each.value}"
  treat_missing_data  = "notBreaching"

  dimensions = {
    ServiceName = each.value
    ClusterName = var.ecs_cluster_name
  }

  alarm_actions             = [aws_sns_topic.alerts.arn]
  ok_actions                = [aws_sns_topic.alerts.arn]
  insufficient_data_actions = []

  tags = var.tags
}

resource "aws_cloudwatch_metric_alarm" "service_memory_high" {
  for_each = toset(local.services)

  alarm_name          = "${var.name_prefix}-${each.value}-memory-high-${var.environment}"
  comparison_operator = "GreaterThanThreshold"
  evaluation_periods  = 2
  metric_name         = "MemoryUtilization"
  namespace           = "AWS/ECS"
  period              = 120
  statistic           = "Average"
  threshold           = 80
  alarm_description   = "Memory utilization exceeds 80% for ${each.value}"
  treat_missing_data  = "notBreaching"

  dimensions = {
    ServiceName = each.value
    ClusterName = var.ecs_cluster_name
  }

  alarm_actions = [aws_sns_topic.alerts.arn]
  ok_actions    = [aws_sns_topic.alerts.arn]

  tags = var.tags
}

# ── CloudWatch Dashboard ──────────────────────────────────────────────────────

resource "aws_cloudwatch_dashboard" "main" {
  dashboard_name = "${var.name_prefix}-${var.environment}"

  dashboard_body = jsonencode({
    widgets = [
      {
        type   = "text"
        x      = 0; y = 0; width = 24; height = 1
        properties = { markdown = "## TrueMarketplace - ${var.environment} Dashboard" }
      },
      {
        type = "metric"
        x = 0; y = 1; width = 12; height = 6
        properties = {
          title  = "ECS CPU Utilization by Service"
          view   = "timeSeries"
          stacked = false
          metrics = [for svc in local.services : ["AWS/ECS", "CPUUtilization", "ClusterName", var.ecs_cluster_name, "ServiceName", svc]]
          period = 60
          stat   = "Average"
          region = var.aws_region
        }
      },
      {
        type = "metric"
        x = 12; y = 1; width = 12; height = 6
        properties = {
          title  = "ECS Memory Utilization by Service"
          view   = "timeSeries"
          metrics = [for svc in local.services : ["AWS/ECS", "MemoryUtilization", "ClusterName", var.ecs_cluster_name, "ServiceName", svc]]
          period = 60
          stat   = "Average"
          region = var.aws_region
        }
      },
      {
        type = "metric"
        x = 0; y = 7; width = 12; height = 6
        properties = {
          title  = "ALB Request Count"
          view   = "timeSeries"
          metrics = [["AWS/ApplicationELB", "RequestCount", "LoadBalancer", var.alb_name]]
          period = 60
          stat   = "Sum"
          region = var.aws_region
        }
      },
      {
        type = "metric"
        x = 12; y = 7; width = 12; height = 6
        properties = {
          title  = "ALB 5xx Errors"
          view   = "timeSeries"
          metrics = [["AWS/ApplicationELB", "HTTPCode_ELB_5XX_Count", "LoadBalancer", var.alb_name]]
          period = 60
          stat   = "Sum"
          region = var.aws_region
        }
      }
    ]
  })
}

# ── Log Metric Filters ────────────────────────────────────────────────────────

resource "aws_cloudwatch_log_metric_filter" "order_placed" {
  name           = "${var.name_prefix}-order-placed-count"
  pattern        = "[INFO] Order * placed successfully"
  log_group_name = "/truemarketplace/order-service/${var.environment}"

  metric_transformation {
    name      = "OrderPlacedCount"
    namespace = "TrueMarketplace/${var.environment}"
    value     = "1"
    unit      = "Count"
  }
}

resource "aws_cloudwatch_log_metric_filter" "payment_failed" {
  name           = "${var.name_prefix}-payment-failed-count"
  pattern        = "[WARN] Payment * failed"
  log_group_name = "/truemarketplace/payment-service/${var.environment}"

  metric_transformation {
    name      = "PaymentFailedCount"
    namespace = "TrueMarketplace/${var.environment}"
    value     = "1"
    unit      = "Count"
  }
}
