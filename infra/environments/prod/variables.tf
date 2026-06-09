variable "aws_region" {
  description = "AWS region"
  type        = string
  default     = "us-east-1"
}

variable "vpc_cidr" {
  description = "VPC CIDR block"
  type        = string
  default     = "10.0.0.0/16"
}

variable "domain_name" {
  description = "Primary domain name for the marketplace"
  type        = string
}

variable "acm_certificate_arn" {
  description = "ACM certificate ARN for HTTPS"
  type        = string
}

variable "authorizer_lambda_arn" {
  description = "ARN of the Cognito JWT Lambda authorizer"
  type        = string
}

variable "alb_dns_name" {
  description = "Internal ALB DNS name for service routing"
  type        = string
  default     = "internal-alb.truemarketplace.internal"
}

variable "alb_name" {
  description = "ALB name for CloudWatch metrics"
  type        = string
  default     = "tm-prod-alb"
}

variable "alert_email_addresses" {
  description = "Email addresses to receive operational alerts"
  type        = list(string)
  default     = []
}
