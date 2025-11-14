from celery import Task
from app.celery_app import celery_app
import time
import logging
import httpx
import json
from typing import Dict, Any

from app.services.llm_service import LLMExtractionService
from app.services.storage_service import StorageService
from app.models.schemas import ExtractionResult
from app.config import settings

logger = logging.getLogger(__name__)

class ExtractionTask(Task):
    """Base task with shared resources"""
    _llm_service = None
    _storage_service = None
    
    @property
    def llm_service(self):
        if self._llm_service is None:
            self._llm_service = LLMExtractionService()
        return self._llm_service
    
    @property
    def storage_service(self):
        if self._storage_service is None:
            self._storage_service = StorageService()
        return self._storage_service

@celery_app.task(base=ExtractionTask, bind=True, name='process_document_extraction')
async def process_document_extraction(
    self,
    document_id: str,
    ocr_result: Dict[str, Any],
    document_type: str,
    project_id: str
):
    """Extract structured data from OCR result using LLM"""
    start_time = time.time()
    
    try:
        logger.info(f"Starting extraction for document {document_id}")
        
        # Extract structured data using LLM
        extraction_result = await self.llm_service.extract_structured_data(
            ocr_text=ocr_result['text'],
            document_type=document_type,
            project_context={'project_id': project_id}
        )
        
        extraction_result.document_id = document_id
        extraction_result.processing_time = time.time() - start_time
        
        if not extraction_result.success:
            raise Exception(f"Extraction failed: {extraction_result.error_message}")
        
        # Save extraction result to storage
        extraction_json = json.dumps(extraction_result.dict()).encode('utf-8')
        await self.storage_service.upload_result(
            document_id,
            'extraction_result',
            extraction_json
        )
        
        # Send results to .NET API
        await send_extraction_to_api(document_id, extraction_result)
        
        logger.info(f"Extraction completed for document {document_id}: "
                   f"{len(extraction_result.extracted_fields)} fields, "
                   f"{len(extraction_result.extracted_risks)} risks, "
                   f"{len(extraction_result.extracted_issues)} issues")
        
        return extraction_result.dict()
        
    except Exception as e:
        logger.error(f"Error in extraction for document {document_id}: {e}")
        raise self.retry(exc=e, countdown=60)

async def send_extraction_to_api(document_id: str, result: ExtractionResult):
    """Send extraction results back to .NET API"""
    
    url = f"{settings.api_base_url}/documents/{document_id}/extraction"
    
    payload = {
        'documentId': document_id,
        'extractedFields': [field.dict() for field in result.extracted_fields],
        'extractedRisks': [risk.dict() for risk in result.extracted_risks],
        'extractedIssues': [issue.dict() for issue in result.extracted_issues],
        'extractedMetrics': result.extracted_metrics
    }
    
    async with httpx.AsyncClient(timeout=settings.api_timeout) as client:
        try:
            response = await client.post(url, json=payload)
            response.raise_for_status()
            logger.info(f"Successfully sent extraction results for document {document_id}")
        except httpx.HTTPError as e:
            logger.error(f"Failed to send extraction results to API: {e}")
            raise

async def report_processing_failure(document_id: str, error_message: str):
    """Report processing failure to .NET API"""
    
    url = f"{settings.api_base_url}/documents/{document_id}/processing-failed"
    
    payload = {
        'documentId': document_id,
        'errorMessage': error_message
    }
    
    async with httpx.AsyncClient(timeout=settings.api_timeout) as client:
        try:
            response = await client.post(url, json=payload)
            response.raise_for_status()
            logger.info(f"Reported processing failure for document {document_id}")
        except httpx.HTTPError as e:
            logger.error(f"Failed to report processing failure to API: {e}")