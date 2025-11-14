#!/bin/bash

echo "Stopping PMO System..."
cd infra
docker-compose down
echo "PMO System stopped."