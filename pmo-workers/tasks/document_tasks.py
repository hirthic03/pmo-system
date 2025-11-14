# pmo-workers/tasks/document_tasks.py
from celery import Task
from celery_app import app
import logging
import traceback
from minio import Minio
import requests

logger = logging.getLogger(__name__)

class DocumentTask(Task):
    """Base task with error handling"""
    
    def on_failure(self, exc, task_id, args, kwargs, einfo):
        logger.error(f"Task {task_id} failed: {exc}")
        # Send notification to monitoring
        
    def on_retry(self, exc, task_id, args, kwargs, einfo):
        logger.warning(f"Task {task_id} retrying: {exc}")

@app.task(base=DocumentTask, bind=True, max_retries=3)
def process_document(self, document_id, document_path):
    """Process uploaded document"""
    try:
        logger.info(f"Processing document {document_id}")
        
        # Download from MinIO
        minio_client = Minio(
            os.getenv('MINIO_ENDPOINT', 'localhost:9000'),
            access_key=os.getenv('MINIO_ACCESS_KEY'),
            secret_key=os.getenv('MINIO_SECRET_KEY'),
            secure=False
        )
        
        # Process document
        # ... processing logic ...
        
        # Update status via API
        api_url = os.getenv('API_URL', 'http://pmo-api:80')
        response = requests.patch(
            f"{api_url}/api/documents/{document_id}",
            json={"status": "processed", "processedAt": datetime.utcnow().isoformat()}
        )
        response.raise_for_status()
        
        return {"status": "success", "document_id": document_id}
        
    except Exception as exc:
        logger.error(f"Error processing document {document_id}: {exc}")
        logger.error(traceback.format_exc())
        
        # Retry with exponential backoff
        raise self.retry(exc=exc, countdown=2 ** self.request.retries)

@app.task(bind=True)
def generate_project_report(self, project_id):
    """Generate project report"""
    try:
        # Implementation here
        pass
    except Exception as exc:
        logger.error(f"Error generating report for project {project_id}: {exc}")
        raise