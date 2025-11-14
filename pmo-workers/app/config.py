from pydantic_settings import BaseSettings
from typing import Optional
import os

class Settings(BaseSettings):
    # FastAPI settings
    app_name: str = "PMO OCR Worker"
    app_version: str = "1.0.0"
    debug: bool = False
    host: str = "0.0.0.0"
    port: int = 8000
    
    # Celery settings
    celery_broker_url: str = "redis://localhost:6379/0"
    celery_result_backend: str = "redis://localhost:6379/0"
    celery_task_default_queue: str = "pmo_ocr_tasks"
    
    # RabbitMQ settings
    rabbitmq_host: str = "localhost"
    rabbitmq_port: int = 5672
    rabbitmq_user: str = "guest"
    rabbitmq_password: str = "guest"
    rabbitmq_exchange: str = "pmo-events"
    
    # MinIO settings
    minio_endpoint: str = "localhost:9000"
    minio_access_key: str = "minioadmin"
    minio_secret_key: str = "minioadmin"
    minio_bucket_name: str = "pmo-documents"
    minio_use_ssl: bool = False
    
    # Ollama settings
    ollama_host: str = "http://localhost:11434"
    ollama_model: str = "llama3.2"
    ollama_timeout: int = 300
    
    # .NET API callback
    api_base_url: str = "http://localhost:5000/api"
    api_timeout: int = 30
    
    # Tesseract settings
    tesseract_path: Optional[str] = None
    tesseract_lang: str = "eng"
    
    # Processing settings
    max_file_size_mb: int = 50
    max_pages_per_pdf: int = 100
    ocr_confidence_threshold: float = 0.6
    extraction_confidence_threshold: float = 0.7
    max_retries: int = 3
    retry_delay: int = 5
    
    class Config:
        env_file = ".env"
        env_file_encoding = "utf-8"

settings = Settings()