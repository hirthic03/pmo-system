import pytesseract
from PIL import Image
import cv2
import numpy as np
from pdf2image import convert_from_path, convert_from_bytes
import io
from typing import List, Dict, Any, Optional, Tuple
import time
import logging
from pathlib import Path
import tempfile

from app.models.schemas import OCRResult, DocumentType
from app.config import settings

logger = logging.getLogger(__name__)

class OCRService:
    def __init__(self):
        if settings.tesseract_path:
            pytesseract.pytesseract.tesseract_cmd = settings.tesseract_path
        
        # Test Tesseract installation
        try:
            pytesseract.get_tesseract_version()
            logger.info("Tesseract OCR initialized successfully")
        except Exception as e:
            logger.error(f"Tesseract initialization failed: {e}")
            raise
    
    async def process_document(
        self, 
        file_content: bytes, 
        document_type: DocumentType,
        filename: Optional[str] = None
    ) -> OCRResult:
        """Process document and extract text using OCR"""
        start_time = time.time()
        
        try:
            if document_type == DocumentType.PDF:
                result = await self._process_pdf(file_content)
            elif document_type == DocumentType.IMAGE:
                result = await self._process_image(file_content)
            elif document_type == DocumentType.WORD:
                result = await self._process_word(file_content)
            elif document_type == DocumentType.EXCEL:
                result = await self._process_excel(file_content)
            elif document_type == DocumentType.TEXT:
                result = await self._process_text(file_content)
            else:
                raise ValueError(f"Unsupported document type: {document_type}")
            
            processing_time = time.time() - start_time
            result.processing_time = processing_time
            
            logger.info(f"Document processed successfully in {processing_time:.2f}s")
            return result
            
        except Exception as e:
            logger.error(f"Error processing document: {e}")
            return OCRResult(
                success=False,
                text="",
                confidence=0.0,
                processing_time=time.time() - start_time,
                error_message=str(e)
            )
    
    async def _process_pdf(self, file_content: bytes) -> OCRResult:
        """Process PDF document"""
        pages_data = []
        all_text = []
        total_confidence = 0
        
        with tempfile.NamedTemporaryFile(suffix='.pdf', delete=False) as tmp_file:
            tmp_file.write(file_content)
            tmp_file_path = tmp_file.name
        
        try:
            # Convert PDF to images
            images = convert_from_path(
                tmp_file_path,
                dpi=300,
                first_page=1,
                last_page=min(settings.max_pages_per_pdf, 999)
            )
            
            for page_num, image in enumerate(images, 1):
                # Preprocess image
                processed_image = self._preprocess_image(np.array(image))
                
                # Perform OCR with detailed output
                ocr_data = pytesseract.image_to_data(
                    processed_image,
                    lang=settings.tesseract_lang,
                    output_type=pytesseract.Output.DICT
                )
                
                # Extract text and confidence
                page_text = []
                page_confidence = []
                
                for i in range(len(ocr_data['text'])):
                    if ocr_data['text'][i].strip():
                        page_text.append(ocr_data['text'][i])
                        if ocr_data['conf'][i] > 0:
                            page_confidence.append(ocr_data['conf'][i])
                
                text = ' '.join(page_text)
                confidence = np.mean(page_confidence) / 100 if page_confidence else 0
                
                all_text.append(text)
                total_confidence += confidence
                
                pages_data.append({
                    'page_number': page_num,
                    'text': text,
                    'confidence': confidence,
                    'word_count': len(page_text),
                    'bounding_boxes': self._extract_bounding_boxes(ocr_data)
                })
                
                logger.debug(f"Processed PDF page {page_num} with confidence {confidence:.2f}")
        
        finally:
            # Clean up temp file
            Path(tmp_file_path).unlink(missing_ok=True)
        
        avg_confidence = total_confidence / len(pages_data) if pages_data else 0
        
        return OCRResult(
            success=True,
            text='\n\n'.join(all_text),
            confidence=avg_confidence,
            pages=pages_data,
            processing_time=0  # Will be set by caller
        )
    
    async def _process_image(self, file_content: bytes) -> OCRResult:
        """Process image file"""
        # Convert bytes to image
        image = Image.open(io.BytesIO(file_content))
        image_np = np.array(image)
        
        # Preprocess image
        processed_image = self._preprocess_image(image_np)
        
        # Perform OCR
        ocr_data = pytesseract.image_to_data(
            processed_image,
            lang=settings.tesseract_lang,
            output_type=pytesseract.Output.DICT
        )
        
        # Extract text and confidence
        text_parts = []
        confidences = []
        
        for i in range(len(ocr_data['text'])):
            if ocr_data['text'][i].strip():
                text_parts.append(ocr_data['text'][i])
                if ocr_data['conf'][i] > 0:
                    confidences.append(ocr_data['conf'][i])
        
        text = ' '.join(text_parts)
        confidence = np.mean(confidences) / 100 if confidences else 0
        
        return OCRResult(
            success=True,
            text=text,
            confidence=confidence,
            pages=[{
                'page_number': 1,
                'text': text,
                'confidence': confidence,
                'bounding_boxes': self._extract_bounding_boxes(ocr_data)
            }],
            processing_time=0
        )
    
    async def _process_word(self, file_content: bytes) -> OCRResult:
        """Process Word document"""
        from docx import Document
        
        doc = Document(io.BytesIO(file_content))
        
        # Extract text from paragraphs
        text_parts = []
        for paragraph in doc.paragraphs:
            if paragraph.text.strip():
                text_parts.append(paragraph.text)
        
        # Extract text from tables
        for table in doc.tables:
            for row in table.rows:
                for cell in row.cells:
                    if cell.text.strip():
                        text_parts.append(cell.text)
        
        text = '\n'.join(text_parts)
        
        return OCRResult(
            success=True,
            text=text,
            confidence=1.0,  # Direct text extraction, no OCR needed
            pages=[{
                'page_number': 1,
                'text': text,
                'confidence': 1.0,
                'word_count': len(text.split())
            }],
            processing_time=0
        )
    
    async def _process_excel(self, file_content: bytes) -> OCRResult:
        """Process Excel document"""
        import pandas as pd
        
        excel_file = io.BytesIO(file_content)
        
        # Read all sheets
        excel_data = pd.read_excel(excel_file, sheet_name=None)
        
        text_parts = []
        pages = []
        
        for sheet_name, df in excel_data.items():
            # Convert dataframe to text
            sheet_text = f"Sheet: {sheet_name}\n"
            sheet_text += df.to_string()
            text_parts.append(sheet_text)
            
            pages.append({
                'page_number': len(pages) + 1,
                'sheet_name': sheet_name,
                'text': sheet_text,
                'confidence': 1.0,
                'row_count': len(df),
                'column_count': len(df.columns)
            })
        
        text = '\n\n'.join(text_parts)
        
        return OCRResult(
            success=True,
            text=text,
            confidence=1.0,
            pages=pages,
            processing_time=0
        )
    
    async def _process_text(self, file_content: bytes) -> OCRResult:
        """Process plain text file"""
        try:
            text = file_content.decode('utf-8')
        except UnicodeDecodeError:
            text = file_content.decode('latin-1')
        
        return OCRResult(
            success=True,
            text=text,
            confidence=1.0,
            pages=[{
                'page_number': 1,
                'text': text,
                'confidence': 1.0,
                'word_count': len(text.split())
            }],
            processing_time=0
        )
    
    def _preprocess_image(self, image: np.ndarray) -> np.ndarray:
        """Preprocess image for better OCR results"""
        # Convert to grayscale if needed
        if len(image.shape) == 3:
            gray = cv2.cvtColor(image, cv2.COLOR_RGB2GRAY)
        else:
            gray = image
        
        # Apply thresholding to get binary image
        _, binary = cv2.threshold(gray, 0, 255, cv2.THRESH_BINARY + cv2.THRESH_OTSU)
        
        # Denoise
        denoised = cv2.medianBlur(binary, 3)
        
        # Deskew if needed
        angle = self._get_skew_angle(denoised)
        if abs(angle) > 0.5:
            denoised = self._rotate_image(denoised, angle)
        
        return denoised
    
    def _get_skew_angle(self, image: np.ndarray) -> float:
        """Detect skew angle in image"""
        coords = np.column_stack(np.where(image > 0))
        if len(coords) < 100:
            return 0.0
        
        angle = cv2.minAreaRect(coords)[-1]
        if angle < -45:
            angle = -(90 + angle)
        else:
            angle = -angle
        return angle
    
    def _rotate_image(self, image: np.ndarray, angle: float) -> np.ndarray:
        """Rotate image by given angle"""
        (h, w) = image.shape[:2]
        center = (w // 2, h // 2)
        M = cv2.getRotationMatrix2D(center, angle, 1.0)
        rotated = cv2.warpAffine(
            image, 
            M, 
            (w, h),
            flags=cv2.INTER_CUBIC,
            borderMode=cv2.BORDER_REPLICATE
        )
        return rotated
    
    def _extract_bounding_boxes(self, ocr_data: Dict) -> List[Dict]:
        """Extract bounding box information from OCR data"""
        boxes = []
        n_boxes = len(ocr_data['text'])
        
        for i in range(n_boxes):
            if ocr_data['text'][i].strip() and ocr_data['conf'][i] > 0:
                boxes.append({
                    'text': ocr_data['text'][i],
                    'confidence': ocr_data['conf'][i] / 100,
                    'left': ocr_data['left'][i],
                    'top': ocr_data['top'][i],
                    'width': ocr_data['width'][i],
                    'height': ocr_data['height'][i]
                })
        
        return boxes