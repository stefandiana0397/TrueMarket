output "ecr_repository_url" { value = aws_ecr_repository.service.repository_url }
output "service_name" { value = aws_ecs_service.service.name }
output "target_group_arn" { value = aws_lb_target_group.service.arn }
output "log_group_name" { value = aws_cloudwatch_log_group.service.name }
