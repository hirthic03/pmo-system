.PHONY: help setup build up down restart logs clean test

# Default target
help:
	@echo "PMO System Management Commands"
	@echo "=============================="
	@echo "make setup     - Initial setup and configuration"
	@echo "make build     - Build all services"
	@echo "make up        - Start all services"
	@echo "make down      - Stop all services"
	@echo "make restart   - Restart all services"
	@echo "make logs      - View logs (all services)"
	@echo "make clean     - Remove all containers and volumes"
	@echo "make test      - Run tests"
	@echo "make dev       - Start in development mode"
	@echo "make prod      - Start in production mode"

setup:
	@./setup.sh

build:
	@echo "Building services..."
	@cd infra && docker-compose build

up:
	@echo "Starting services..."
	@cd infra && docker-compose up -d
	@echo "Services started. View logs with 'make logs'"

down:
	@echo "Stopping services..."
	@cd infra && docker-compose down

restart:
	@make down
	@make up

logs:
	@cd infra && docker-compose logs -f

clean:
	@./clean.sh

test:
	@echo "Running backend tests..."
	@cd pmo-backend && dotnet test
	@echo "Running frontend tests..."
	@cd pmo-frontend && npm test
	@echo "Running Python tests..."
	@cd pmo-workers && python -m pytest

dev:
	@echo "Starting in development mode..."
	@cd infra && docker-compose -f docker-compose.yml -f docker-compose.dev.yml up

prod:
	@echo "Starting in production mode..."
	@cd infra && docker-compose -f docker-compose.yml up -d

# Service-specific commands
api-logs:
	@cd infra && docker-compose logs -f pmo-api

worker-logs:
	@cd infra && docker-compose logs -f pmo-celery-worker

db-shell:
	@cd infra && docker-compose exec postgres psql -U pmo_user -d pmo_db

redis-cli:
	@cd infra && docker-compose exec redis redis-cli

api-shell:
	@cd infra && docker-compose exec pmo-api /bin/bash

migrate:
	@cd infra && docker-compose exec pmo-api dotnet ef database update

migrate-create:
	@cd pmo-backend && dotnet ef migrations add $(name) -c PMODbContext -p src/PMO.Infrastructure -s src/PMO.API