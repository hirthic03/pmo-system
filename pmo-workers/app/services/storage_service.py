from minio import Minio
from minio.error import S3Error
import io
import logging
from typing import Optional
from urllib.parse import urlparse

from app.config import settings

logger = logging.getLogger(__name__)

class StorageService:
    def __init__(self):
        self.client = Minio(
            settings.minio_endpoint,
            access_key=settings.minio_access_key,
            secret_key=settings.minio_secret_key,
            secure=settings.minio_use_ssl
        )
        
        # Ensure bucket exists
        self._ensure_bucket_exists()
    
    def _ensure_bucket_exists(self):
        """Ensure the bucket exists"""
        try:
            if not self.client.bucket_exists(settings.minio_bucket_name):
                self.client.make_bucket(settings.minio_bucket_name)
                logger.info(f"Created bucket: {settings.minio_bucket_name}")
        except S3Error as e:
            logger.error(f"Error ensuring bucket exists: {e}")
    
    async def download_document(self, blob_uri: str) -> bytes:
        """Download document from MinIO"""
        try:
            # Parse the blob URI
            # Format: minio://bucket/container/filename
            parsed = urlparse(blob_uri)
            
            if parsed.scheme == 'minio':
                bucket = parsed.netloc
                object_name = parsed.path.lstrip('/')
            else:
                # Assume it's just the object path
                bucket = settings.minio_bucket_name
                object_name = blob_uri
            
            # Download the object
            response = self.client.get_object(bucket, object_name)
            data = response.read()
            response.close()
            response.release_conn()
            
            logger.info(f"Downloaded document: {object_name} ({len(data)} bytes)")
            return data
            
        except S3Error as e:
            logger.error(f"Error downloading document: {e}")
            raise
    
    async def upload_result(
        self,
        document_id: str,
        result_type: str,
        content: bytes,
        content_type: str = 'application/json'
    ) -> str:
        """Upload processing result to MinIO"""
        try:
            object_name = f"results/{document_id}/{result_type}.json"
            
            # Upload the result
            self.client.put_object(
                settings.minio_bucket_name,
                object_name,
                io.BytesIO(content),
                length=len(content),
                content_type=content_type
            )
            
            logger.info(f"Uploaded result: {object_name}")
            return f"minio://{settings.minio_bucket_name}/{object_name}"
            
        except S3Error as e:
            logger.error(f"Error uploading result: {e}")
            raise
    
    async def get_document_metadata(self, blob_uri: str) -> Optional[Dict[str, Any]]:
        """Get document metadata from MinIO"""
        try:
            parsed = urlparse(blob_uri)
            
            if parsed.scheme == 'minio':
                bucket = parsed.netloc
                object_name = parsed.path.lstrip('/')
            else:
                bucket = settings.minio_bucket_name
                object_name = blob_uri
            
            stat = self.client.stat_object(bucket, object_name)
            
            return {
                'size': stat.size,
                'last_modified': stat.last_modified,
                'etag': stat.etag,
                'content_type': stat.content_type,
                'metadata': stat.metadata
            }
            
        except S3Error as e:
            logger.error(f"Error getting document metadata: {e}")
            return None