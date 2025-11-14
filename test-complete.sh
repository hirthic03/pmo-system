#!/bin/bash

# Complete PMO System Test Suite
set -e

echo "========================================="
echo "PMO System Complete Test Suite"
echo "========================================="

# Colors
GREEN='\033[0;32m'
RED='\033[0;31m'
NC='\033[0m'

# Test counters
TESTS_PASSED=0
TESTS_FAILED=0

# Test function
run_test() {
    local test_name=$1
    local test_command=$2
    
    echo -n "Testing $test_name... "
    
    if eval $test_command > /dev/null 2>&1; then
        echo -e "${GREEN}✓ PASSED${NC}"
        ((TESTS_PASSED++))
        return 0
    else
        echo -e "${RED}✗ FAILED${NC}"
        ((TESTS_FAILED++))
        return 1
    fi
}

# Infrastructure tests
echo -e "\n=== Infrastructure Tests ==="
run_test "PostgreSQL" "docker-compose exec -T postgres pg_isready"
run_test "Redis" "docker-compose exec -T redis redis-cli ping"
run_test "RabbitMQ" "curl -s -u admin:admin123 http://localhost:15672/api/overview"
run_test "MinIO" "curl -s http://localhost:9000/minio/health/live"
run_test "Ollama" "curl -s http://localhost:11434/api/tags"

# API tests
echo -e "\n=== API Tests ==="
run_test "API Health" "curl -f -s http://localhost:5000/health/live"
run_test "API Ready" "curl -f -s http://localhost:5000/health/ready"
run_test "API Metrics" "curl -f -s http://localhost:5000/metrics"
run_test "API Swagger" "curl -f -s http://localhost:5000/swagger/v1/swagger.json"

# Worker tests
echo -e "\n=== Worker Tests ==="
run_test "Worker API Health" "curl -f -s http://localhost:8000/health"
run_test "Celery Workers" "docker-compose exec -T pmo-celery-worker celery -A app.celery_app inspect ping"

# Frontend tests
echo -e "\n=== Frontend Tests ==="
run_test "Frontend Health" "curl -f -s http://localhost:3000"
run_test "Frontend Assets" "curl -f -s http://localhost:3000/assets/index.js"

# SignalR tests
echo -e "\n=== SignalR Tests ==="
run_test "Project Hub" "curl -f -s http://localhost:5000/hubs/project/negotiate"
run_test "Document Hub" "curl -f -s http://localhost:5000/hubs/document/negotiate"

# Security tests
echo -e "\n=== Security Tests ==="
run_test "CORS Headers" "curl -I -s http://localhost:5000/api/projects | grep -i access-control"
run_test "Security Headers" "curl -I -s http://localhost:3000 | grep -i x-frame-options"

# Performance tests
echo -e "\n=== Performance Tests ==="
run_test "API Response Time" "[[ $(curl -w '%{time_total}' -o /dev/null -s http://localhost:5000/health/live | cut -d. -f1) -lt 2 ]]"

# Integration tests
echo -e "\n=== Integration Tests ==="

# Create test project
PROJECT_ID=$(curl -s -X POST http://localhost:5000/api/projects \
    -H "Content-Type: application/json" \
    -H "Authorization: Bearer test-token" \
    -d '{
        "name": "Integration Test Project",
        "code": "TEST-'$(date +%s)'",
        "startDate": "2024-01-01"
    }' | grep -o '"id":"[^"]*' | cut -d'"' -f4)

if [ ! -z "$PROJECT_ID" ]; then
    echo -e "${GREEN}✓ Project Created: $PROJECT_ID${NC}"
    ((TESTS_PASSED++))
else
    echo -e "${RED}✗ Failed to create project${NC}"
    ((TESTS_FAILED++))
fi

# Summary
echo -e "\n========================================="
echo "Test Results:"
echo -e "Passed: ${GREEN}$TESTS_PASSED${NC}"
echo -e "Failed: ${RED}$TESTS_FAILED${NC}"
echo "========================================="

if [ $TESTS_FAILED -eq 0 ]; then
    echo -e "${GREEN}All tests passed!${NC}"
    exit 0
else
    echo -e "${RED}Some tests failed!${NC}"
    exit 1
fi