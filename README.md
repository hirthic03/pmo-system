# PMO System - Setup and Installation Guide

## Prerequisites

- Docker & Docker Compose (v2.0+)
- .NET 8 SDK
- Node.js (v18+) & npm
- Python 3.11+
- Git
- 8GB+ RAM recommended
- 20GB+ free disk space

## Quick Start
```bash
# Clone the repository
git clone https://github.com/your-org/pmo-system.git
cd pmo-system

# Run setup script
./setup.sh

# Or use Make
make setup
make up
```

## Manual Setup

### 1. Environment Configuration
```bash
cd infra
cp .env.example .env
# Edit .env with your configurations
```

### 2. Build Services
```bash
# Build .NET API
cd pmo-backend
dotnet restore
dotnet build

# Build Python Workers
cd ../pmo-workers
pip install -r requirements.txt

# Build Frontend
cd ../pmo-frontend
npm install
npm run build
```

### 3. Start Services
```bash
cd infra
docker-compose up -d
```

### 4. Run Migrations
```bash
docker-compose exec pmo-api dotnet ef database update
```

## Accessing the System

| Service | URL | Credentials |
|---------|-----|-------------|
| Frontend | http://localhost:3000 | admin@example.com / password |
| API Swagger | http://localhost:5000 | - |
| RabbitMQ | http://localhost:15672 | admin / admin123 |
| MinIO Console | http://localhost:9001 | minioadmin / minioadmin |
| Grafana | http://localhost:3001 | admin / admin123 |

## Development Mode
```bash
# Start with hot-reload
make dev

# Or manually
cd infra
docker-compose -f docker-compose.yml -f docker-compose.dev.yml up
```

## Testing
```bash
# Run all tests
make test

# Integration tests
./test-system.sh

# API tests only
cd pmo-backend && dotnet test

# Frontend tests
cd pmo-frontend && npm test
```

## Troubleshooting

### Services not starting
```bash
# Check logs
docker-compose logs [service-name]

# Restart specific service
docker-compose restart [service-name]

# Check health
docker-compose ps
```

### Database issues
```bash
# Connect to database
docker-compose exec postgres psql -U pmo_user -d pmo_db

# Reset database
docker-compose exec pmo-api dotnet ef database drop
docker-compose exec pmo-api dotnet ef database update
```

### Port conflicts

Edit `docker-compose.yml` to change port mappings:
- API: 5000 → change `5000:80`
- Frontend: 3000 → change `3000:80`
- PostgreSQL: 5432 → change `5432:5432`

### Memory issues

Increase Docker memory allocation:
- Docker Desktop: Settings → Resources → Memory → 4GB+
- Linux: Check `docker system info`

### Ollama model issues
```bash
# Manually pull model
docker-compose exec ollama ollama pull llama3.2

# Check available models
docker-compose exec ollama ollama list
```

## Production Deployment

1. Update `.env` with production values
2. Enable HTTPS in nginx configuration
3. Use external databases/services
4. Configure proper authentication
5. Set up monitoring and backups
```bash
# Production start
make prod
```

## Monitoring

Access Grafana at http://localhost:3001

Default dashboards:
- System Overview
- API Performance
- Document Processing
- Database Metrics

## Backup and Restore

### Backup
```bash
# Database backup
docker-compose exec postgres pg_dump -U pmo_user pmo_db > backup.sql

# MinIO backup
docker-compose exec minio mc mirror myminio/pmo-documents ./backup/
```

### Restore
```bash
# Database restore
docker-compose exec -T postgres psql -U pmo_user pmo_db < backup.sql

# MinIO restore
docker-compose exec minio mc mirror ./backup/ myminio/pmo-documents
```

## Stopping the System
```bash
# Stop services (keep data)
make down

# Stop and remove all data
make clean
```

## Support

For issues, please check:
1. Service logs: `docker-compose logs -f [service]`
2. Health endpoints: `/health/live` and `/health/ready`
3. GitHub Issues: https://github.com/your-org/pmo-system/issues