from pydantic import BaseModel, Field, validator
from typing import List, Optional, Dict, Any
from datetime import datetime
from enum import Enum

class DocumentType(str, Enum):
    PDF = "PDF"
    WORD = "Word"
    EXCEL = "Excel"
    POWERPOINT = "PowerPoint"
    IMAGE = "Image"
    TEXT = "Text"
    UNKNOWN = "Unknown"

class DocumentStatus(str, Enum):
    QUEUED = "Queued"
    PROCESSING = "Processing"
    PROCESSED = "Processed"
    FAILED = "Failed"
    REJECTED = "Rejected"

class ExtractedField(BaseModel):
    field_name: str = Field(..., description="Name of the extracted field")
    field_type: str = Field(..., description="Type of the field (text, date, number, etc.)")
    value: Optional[str] = Field(None, description="Extracted value")
    confidence: float = Field(..., ge=0, le=1, description="Confidence score")
    page_number: Optional[int] = Field(None, description="Page number where field was found")
    bounding_box: Optional[Dict[str, Any]] = Field(None, description="Bounding box coordinates")
    source_text: Optional[str] = Field(None, description="Source text context")
    
    @validator('confidence')
    def validate_confidence(cls, v):
        return round(v, 4)

class ExtractedRisk(BaseModel):
    title: str
    description: str
    category: str = "General"
    severity: str = Field(..., pattern="^(Low|Medium|High|Critical)$")
    likelihood: str = Field(..., pattern="^(VeryUnlikely|Unlikely|Possible|Likely|VeryLikely)$")
    impact: Optional[str] = None
    owner: Optional[str] = None
    confidence: float = Field(default=0.8, ge=0, le=1)

class ExtractedIssue(BaseModel):
    title: str
    description: str
    category: str = "General"
    priority: str = Field(..., pattern="^(Low|Medium|High|Critical)$")
    impact: Optional[str] = None
    assigned_to: Optional[str] = None
    confidence: float = Field(default=0.8, ge=0, le=1)

class ExtractedMetric(BaseModel):
    metric_name: str
    value: float
    unit: Optional[str] = None
    confidence: float = Field(default=0.8, ge=0, le=1)

class ExtractionResult(BaseModel):
    document_id: str
    success: bool
    extracted_fields: List[ExtractedField] = []
    extracted_risks: List[ExtractedRisk] = []
    extracted_issues: List[ExtractedIssue] = []
    extracted_metrics: Dict[str, float] = {}
    processing_time: float
    error_message: Optional[str] = None
    
class ProcessDocumentRequest(BaseModel):
    document_id: str
    blob_uri: str
    document_type: DocumentType
    project_id: str
    callback_url: Optional[str] = None

class OCRResult(BaseModel):
    success: bool
    text: str
    confidence: float
    pages: List[Dict[str, Any]] = []
    processing_time: float
    error_message: Optional[str] = None

class HealthCheck(BaseModel):
    status: str
    version: str
    timestamp: datetime
    services: Dict[str, bool]