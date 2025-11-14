from fastapi import FastAPI, HTTPException, BackgroundTasks, status
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse
import logging
import structlog
from datetime import datetime
from contextlib import asynccontextmanager

from app.config import settings
from app.models.schemas import (
    ProcessDocumentRequest, HealthCheck, ExtractionResult
)
from app.celery_app import celery_app
from app.services.storage_service import StorageService

# Configure structured logging
structlog.configure(
    processors=[
        structlog.stdlib.filter_by_level,
        structlog.stdlib.add_logger_name,
        structlog.stdlib.add_log_level,
        structlog.stdlib.PositionalArgumentsFormatter(),
        structlog.processors.TimeStamper(fmt="iso"),
        structlog.processors.StackInfoRenderer(),
        structlog.processors.format_exc_info,
        structlog.processors.UnicodeDecoder(),
        structlog.processors.JSONRenderer()
    ],
    context_class=dict,
    logger_factory=structlog.stdlib.LoggerFactory(),
    cache_logger_on_first_use=True,
)

logger = structlog.get_logger()

# Lifespan context manager
@asynccontextmanager
async def lifespan(app: FastAPI):
    # Startup
    logger.info("Starting PMO OCR Worker", version=settings.app_version)
    yield
    # Shutdown
    logger.info("Shutting down PMO OCR Worker")

# Create FastAPI app
app = FastAPI(
    title=settings.app_name,
    version=settings.app_version,
    lifespan=lifespan
)

# Configure CORS
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Health check endpoint
@app.get("/health", response_model=HealthCheck)
async def health_check():
    """Health check endpoint"""
    
    # Check service availability
    services = {
        'celery': check_celery_health(),
        'redis': check_redis_health(),
        'minio': await check_minio_health(),
        'ollama': await check_ollama_health()
    }
    
    all_healthy = all(services.values())
    
    return HealthCheck(
        status="healthy" if all_healthy else "degraded",
        version=settings.app_version,
        timestamp=datetime.utcnow(),
        services=services
    )

def check_celery_health() -> bool:
    """Check if Celery is healthy"""
    try:
        inspector = celery_app.control.inspect()
        stats = inspector.stats()
        return stats is not None
    except:
        return False

def check_redis_health() -> bool:
    """Check if Redis is healthy"""
    try:
        import redis
        r = redis.from_url(settings.celery_broker_url)
        return r.ping()
    except:
        return False

async def check_minio_health() -> bool:
    """Check if MinIO is healthy"""
    try:
        storage = StorageService()
        return storage.client.bucket_exists(settings.minio_bucket_name)
    except:
        return False

async def check_ollama_health() -> bool:
    """Check if Ollama is healthy"""
    try:
        import ollama
        client = ollama.Client(host=settings.ollama_host)
        client.list()
        return True
    except:
        return False

# Process document endpoint
@app.post("/api/process", status_code=status.HTTP_202_ACCEPTED)
async def process_document(request: ProcessDocumentRequest):
    """Queue document for processing"""
    
    try:
        # Send task to Celery
        task = celery_app.send_task(
            'process_document_ocr',
            args=[
                request.document_id,
                request.blob_uri,
                request.document_type.value,
                request.project_id
            ]
        )
        
        logger.info(
            "Document queued for processing",
            document_id=request.document_id,
            task_id=task.id
        )
        
        return {
            "status": "queued",
            "document_id": request.document_id,
            "task_id": task.id
        }
        
    except Exception as e:
        logger.error(
            "Failed to queue document",
            document_id=request.document_id,
            error=str(e)
        )
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=str(e)
        )

# Get task status
@app.get("/api/tasks/{task_id}")
async def get_task_status(task_id: str):
    """Get Celery task status"""
    
    try:
        result = celery_app.AsyncResult(task_id)
        
        return {
            "task_id": task_id,
            "status": result.status,
            "result": result.result if result.ready() else None,
            "info": result.info
        }
    except Exception as e:
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=str(e)
        )

# Error handler
@app.exception_handler(Exception)
async def global_exception_handler(request, exc):
    logger.error(
        "Unhandled exception",
        path=request.url.path,
        method=request.method,
        error=str(exc)
    )
    
    return JSONResponse(
        status_code=500,
        content={
            "detail": "Internal server error",
            "error": str(exc) if settings.debug else None
        }
    )

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(
        "main:app",
        host=settings.host,
        port=settings.port,
        reload=settings.debug
    )