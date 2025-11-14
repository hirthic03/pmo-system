from celery import Task
from app.celery_app import celery_app
import time
import logging
import httpx
import json

from app.services.ocr_service import OCRService
from app.services.storage_service import StorageService
from app.models.schemas import DocumentType, ProcessDocumentRequest

logger = logging.getLogger(__name__)

class OCRTask(Task):
    """Base task with shared resources"""
    _ocr_service = None
    _storage_service = None
    
    @property
    def ocr_service(self):
        if self._ocr_service is None:
            self._ocr_service = OCRService()
        return self._ocr_service
    
    @property
    def storage_service(self):
        if self._storage_service is None:
            self._storage_service = StorageService()
        return self._storage_service

@celery_app.task(base=OCRTask, bind=True, name='process_document_ocr')
async def process_document_ocr(
    self,
    document_id: str,
    blob_uri: str,
    document_type: str,
    project_id: str
):
    """Process document OCR extraction"""
    start_time = time.time()
    
    try:
        logger.info(f"Starting OCR processing for document {document_id}")
        
        # Download document from storage
        document_content = await self.storage_service.download_document(blob_uri)
        
        # Perform OCR
        ocr_result = await self.ocr_service.process_document(
            document_content,
            DocumentType(document_type)
        )
        
        if not ocr_result.success:
            raise Exception(f"OCR failed: {ocr_result.error_message}")
        
        # Save OCR result to storage
        ocr_result_json = json.dumps(ocr_result.dict()).encode('utf-8')
        await self.storage_service.upload_result(
            document_id,
            'ocr_result',
            ocr_result_json
        )
        
        # Trigger extraction task
        extraction_task = celery_app.send_task(
            'process_document_extraction',
            args=[document_id, ocr_result.dict(), document_type, project_id]
        )
        
        logger.info(f"OCR completed for document {document_id}, "
                   f"triggered extraction task {extraction_task.id}")
        
        return {
            'success': True,
            'document_id': document_id,
            'ocr_confidence': ocr_result.confidence,
            'text_length': len(ocr_result.text),
            'page_count': len(ocr_result.pages),
            'processing_time': time.time() - start_time,
            'extraction_task_id': extraction_task.id
        }
        
    except Exception as e:
        logger.error(f"Error in OCR processing for document {document_id}: {e}")
        
        # Report failure to API
        await report_processing_failure(document_id, str(e))
        
        raise self.retry(exc=e, countdown=60)