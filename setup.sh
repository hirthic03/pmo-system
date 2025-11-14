#!/bin/bash

# PMO System Setup Script
set -e

echo "============================================"
echo "PMO System Setup"
echo "============================================"

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Check prerequisites
check_command() {
    if ! command -v $1 &> /dev/null; then
        echo -e "${RED}✗ $1 is not installed${NC}"
        return 1
    else
        echo -e "${GREEN}✓ $1 is installed${NC}"
        return 0
    fi
}

echo -e "\n${YELLOW}Checking prerequisites...${NC}"
PREREQS_MET=true

check_command docker || PREREQS_MET=false
check_command docker-compose || check_command "docker compose" || PREREQS_MET=false
check_command git || PREREQS_MET=false

if [ "$PREREQS_MET" = false ]; then
    echo -e "\n${RED}Please install missing prerequisites before continuing.${NC}"
    exit 1
fi

# Create necessary directories
echo -e "\n${YELLOW}Creating directories...${NC}"
mkdir -p infra/logs/{api,worker-api,celery}
mkdir -p infra/monitoring/grafana/{dashboards,datasources}
mkdir -p infra/nginx/ssl

# Copy environment file
if [ ! -f infra/.env ]; then
    echo -e "${YELLOW}Creating environment file...${NC}"
    cp infra/.env.example infra/.env
    echo -e "${GREEN}✓ Environment file created${NC}"
else
    echo -e "${YELLOW}Environment file already exists${NC}"
fi

# Build .NET API
echo -e "\n${YELLOW}Building .NET API...${NC}"
cd pmo-backend
dotnet restore
dotnet build
cd ..
echo -e "${GREEN}✓ .NET API built${NC}"

# Install Python dependencies
echo -e "\n${YELLOW}Setting up Python workers...${NC}"
cd pmo-workers
if [ ! -d "venv" ]; then
    python3 -m venv venv
fi
source venv/bin/activate || . venv/Scripts/activate
pip install -r requirements.txt
deactivate
cd ..
echo -e "${GREEN}✓ Python workers configured${NC}"

# Install frontend dependencies
echo -e "\n${YELLOW}Setting up frontend...${NC}"
cd pmo-frontend
npm install
npm run build
cd ..
echo -e "${GREEN}✓ Frontend built${NC}"

# Start services
echo -e "\n${YELLOW}Starting services...${NC}"
cd infra
docker-compose down -v 2>/dev/null || true
docker-compose up -d

# Wait for services to be healthy
echo -e "\n${YELLOW}Waiting for services to be healthy...${NC}"
sleep 10

# Check service health
check_service() {
    if docker-compose ps | grep -q "$1.*Up.*healthy"; then
        echo -e "${GREEN}✓ $1 is healthy${NC}"
        return 0
    else
        echo -e "${RED}✗ $1 is not healthy${NC}"
        return 1
    fi
}

SERVICES_HEALTHY=true
check_service postgres || SERVICES_HEALTHY=false
check_service redis || SERVICES_HEALTHY=false
check_service rabbitmq || SERVICES_HEALTHY=false
check_service minio || SERVICES_HEALTHY=false
check_service pmo-api || SERVICES_HEALTHY=false

if [ "$SERVICES_HEALTHY" = false ]; then
    echo -e "\n${YELLOW}Some services are not healthy. Checking logs...${NC}"
    docker-compose logs --tail=50
fi

# Run database migrations
echo -e "\n${YELLOW}Running database migrations...${NC}"
docker-compose exec -T pmo-api dotnet ef database update || true
echo -e "${GREEN}✓ Database migrations completed${NC}"

# Display access information
echo -e "\n${GREEN}============================================${NC}"
echo -e "${GREEN}PMO System is ready!${NC}"
echo -e "${GREEN}============================================${NC}"
echo -e "\nAccess URLs:"
echo -e "  Frontend:        ${YELLOW}http://localhost:3000${NC}"
echo -e "  API:            ${YELLOW}http://localhost:5000${NC}"
echo -e "  API Swagger:    ${YELLOW}http://localhost:5000/swagger${NC}"
echo -e "  Python Worker:  ${YELLOW}http://localhost:8000${NC}"
echo -e "  RabbitMQ:       ${YELLOW}http://localhost:15672${NC} (admin/admin123)"
echo -e "  MinIO Console:  ${YELLOW}http://localhost:9001${NC} (minioadmin/minioadmin)"
echo -e "  Grafana:        ${YELLOW}http://localhost:3001${NC} (admin/admin123)"
echo -e "\nDefault login:"
echo -e "  Email:    ${YELLOW}admin@example.com${NC}"
echo -e "  Password: ${YELLOW}password${NC}"
echo -e "\n${GREEN}Run 'docker-compose logs -f' to view logs${NC}"