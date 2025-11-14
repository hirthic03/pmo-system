#!/bin/bash

echo "WARNING: This will remove all containers, volumes, and data!"
read -p "Are you sure? (y/N) " -n 1 -r
echo
if [[ $REPLY =~ ^[Yy]$ ]]; then
    cd infra
    docker-compose down -v
    docker system prune -af
    rm -rf logs/*
    echo "Cleanup complete."
else
    echo "Cleanup cancelled."
fi