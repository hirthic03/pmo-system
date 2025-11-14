#!/bin/bash

# PMO System Integration Test Script

API_URL="http://localhost:5000/api"
WORKER_URL="http://localhost:8000"

echo "============================================"
echo "PMO System Integration Tests"
echo "============================================"

# Test API Health
echo -n "Testing API health... "
if curl -f -s "$API_URL/health/live" > /dev/null; then
    echo "✓ OK"
else
    echo "✗ FAILED"
fi

# Test Worker Health
echo -n "Testing Worker health... "
if curl -f -s "$WORKER_URL/health" > /dev/null; then
    echo "✓ OK"
else
    echo "✗ FAILED"
fi

# Test Database Connection
echo -n "Testing database connection... "
if curl -f -s "$API_URL/health/ready" > /dev/null; then
    echo "✓ OK"
else
    echo "✗ FAILED"
fi

# Create Test Project
echo -e "\nCreating test project..."
PROJECT_RESPONSE=$(curl -s -X POST "$API_URL/projects" \
    -H "Content-Type: application/json" \
    -H "Authorization: Bearer mock-jwt-token" \
    -d '{
        "name": "Test Project",
        "description": "Integration test project",
        "code": "TEST001",
        "startDate": "2024-01-01",
        "endDate": "2024-12-31",
        "budget": 100000
    }')

PROJECT_ID=$(echo $PROJECT_RESPONSE | grep -o '"id":"[^"]*' | grep -o '[^"]*$')

if [ ! -z "$PROJECT_ID" ]; then
    echo "✓ Project created: $PROJECT_ID"
else
    echo "✗ Failed to create project"
    exit 1
fi

# Upload Test Document
echo -e "\nUploading test document..."
echo "This is a test document for PMO system integration testing." > test.txt

UPLOAD_RESPONSE=$(curl -s -X POST "$API_URL/documents/upload" \
    -H "Authorization: Bearer mock-jwt-token" \
    -F "projectId=$PROJECT_ID" \
    -F "file=@test.txt")

DOCUMENT_ID=$(echo $UPLOAD_RESPONSE | grep -o '"documentId":"[^"]*' | grep -o '[^"]*$')

if [ ! -z "$DOCUMENT_ID" ]; then
    echo "✓ Document uploaded: $DOCUMENT_ID"
else
    echo "✗ Failed to upload document"
fi

# Check Document Processing
echo -n "Checking document processing... "
sleep 5
DOCUMENT_STATUS=$(curl -s "$API_URL/documents/$DOCUMENT_ID" \
    -H "Authorization: Bearer mock-jwt-token" | \
    grep -o '"status":"[^"]*' | grep -o '[^"]*$')

echo "Status: $DOCUMENT_STATUS"

# Get Project Dashboard
echo -e "\nFetching project dashboard..."
DASHBOARD=$(curl -s "$API_URL/projects/$PROJECT_ID/dashboard" \
    -H "Authorization: Bearer mock-jwt-token")

if echo "$DASHBOARD" | grep -q "projectName"; then
    echo "✓ Dashboard retrieved successfully"
else
    echo "✗ Failed to retrieve dashboard"
fi

# Test WebSocket Connection
echo -e "\nTesting SignalR connection..."
if command -v wscat &> /dev/null; then
    timeout 5 wscat -c "ws://localhost:5000/hubs/project" &> /dev/null
    if [ $? -eq 124 ]; then
        echo "✓ SignalR endpoint accessible"
    else
        echo "✗ SignalR connection failed"
    fi
else
    echo "⚠ wscat not installed, skipping WebSocket test"
fi

# Cleanup
rm -f test.txt

echo -e "\n============================================"
echo "Integration tests completed!"
echo "============================================"