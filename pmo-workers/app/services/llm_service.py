import ollama
from typing import Dict, Any, List, Optional
import json
import logging
import asyncio
from tenacity import retry, stop_after_attempt, wait_exponential
import re

from app.models.schemas import (
    ExtractedField, ExtractedRisk, ExtractedIssue, 
    ExtractedMetric, ExtractionResult
)
from app.config import settings

logger = logging.getLogger(__name__)

class LLMExtractionService:
    def __init__(self):
        self.client = ollama.Client(host=settings.ollama_host)
        self.model = settings.ollama_model
        
        # Ensure model is pulled
        try:
            self.client.show(self.model)
            logger.info(f"Ollama model {self.model} is ready")
        except:
            logger.info(f"Pulling Ollama model {self.model}...")
            self.client.pull(self.model)
    
    @retry(
        stop=stop_after_attempt(3),
        wait=wait_exponential(multiplier=1, min=4, max=10)
    )
    async def extract_structured_data(
        self,
        ocr_text: str,
        document_type: str,
        project_context: Optional[Dict[str, Any]] = None
    ) -> ExtractionResult:
        """Extract structured data from OCR text using LLM"""
        
        try:
            # Prepare the prompt
            prompt = self._build_extraction_prompt(ocr_text, document_type, project_context)
            
            # Call Ollama
            response = await self._call_ollama(prompt)
            
            # Parse the response
            extracted_data = self._parse_llm_response(response)
            
            # Convert to structured format
            result = self._structure_extraction_result(extracted_data)
            
            logger.info(f"Successfully extracted {len(result.extracted_fields)} fields, "
                       f"{len(result.extracted_risks)} risks, {len(result.extracted_issues)} issues")
            
            return result
            
        except Exception as e:
            logger.error(f"Error in LLM extraction: {e}")
            return ExtractionResult(
                document_id="",
                success=False,
                error_message=str(e),
                processing_time=0
            )
    
    def _build_extraction_prompt(
        self,
        ocr_text: str,
        document_type: str,
        project_context: Optional[Dict[str, Any]] = None
    ) -> str:
        """Build the extraction prompt for the LLM"""
        
        system_prompt = """You are an expert project management document analyzer. 
        Extract structured information from the provided document text.
        
        Focus on identifying:
        1. Project metadata (name, dates, budget, owners, departments)
        2. Risks (with severity and likelihood assessment)
        3. Issues (with priority and status)
        4. Key metrics and KPIs
        5. Milestones and deadlines
        6. Resources and dependencies
        
        Output MUST be valid JSON following this exact structure:
        {
            "project_info": {
                "name": "string or null",
                "code": "string or null",
                "start_date": "YYYY-MM-DD or null",
                "end_date": "YYYY-MM-DD or null",
                "budget": "number or null",
                "owner": "string or null",
                "department": "string or null"
            },
            "risks": [
                {
                    "title": "string",
                    "description": "string",
                    "severity": "Low|Medium|High|Critical",
                    "likelihood": "VeryUnlikely|Unlikely|Possible|Likely|VeryLikely",
                    "impact": "string or null",
                    "owner": "string or null"
                }
            ],
            "issues": [
                {
                    "title": "string",
                    "description": "string",
                    "priority": "Low|Medium|High|Critical",
                    "status": "Open|InProgress|Resolved|Closed",
                    "assigned_to": "string or null"
                }
            ],
            "metrics": {
                "metric_name": "numeric_value"
            },
            "milestones": [
                {
                    "name": "string",
                    "date": "YYYY-MM-DD or null",
                    "status": "string"
                }
            ]
        }
        
        BE PRECISE. Only extract information explicitly stated in the document.
        If information is not clearly present, use null values.
        Ensure all JSON is valid and properly formatted.
        DO NOT include markdown code blocks in your response."""
        
        user_prompt = f"""Document Type: {document_type}
        
        {f"Project Context: {json.dumps(project_context)}" if project_context else ""}
        
        Document Text:
        {ocr_text[:8000]}  # Limit text to avoid token limits
        
        Extract structured information and return as JSON:"""
        
        return system_prompt + "\n\n" + user_prompt
    
    async def _call_ollama(self, prompt: str) -> str:
        """Call Ollama API"""
        loop = asyncio.get_event_loop()
        
        def sync_generate():
            response = self.client.generate(
                model=self.model,
                prompt=prompt,
                options={
                    'temperature': 0.3,  # Lower temperature for more consistent extraction
                    'top_p': 0.9,
                    'num_predict': 2048,
                    'stop': ['```', '\n\n\n']
                }
            )
            return response['response']
        
        # Run synchronous Ollama call in executor
        response = await loop.run_in_executor(None, sync_generate)
        
        return response
    
    def _parse_llm_response(self, response: str) -> Dict[str, Any]:
        """Parse LLM response to extract JSON"""
        
        # Clean the response
        response = response.strip()
        
        # Remove any markdown code blocks
        response = re.sub(r'```json?\s*', '', response)
        response = re.sub(r'```\s*', '', response)
        
        # Try to find JSON in the response
        json_match = re.search(r'\{.*\}', response, re.DOTALL)
        if json_match:
            response = json_match.group()
        
        try:
            return json.loads(response)
        except json.JSONDecodeError as e:
            logger.error(f"Failed to parse LLM response as JSON: {e}")
            logger.debug(f"Response was: {response[:500]}")
            
            # Return empty structure if parsing fails
            return {
                "project_info": {},
                "risks": [],
                "issues": [],
                "metrics": {},
                "milestones": []
            }
    
    def _structure_extraction_result(self, data: Dict[str, Any]) -> ExtractionResult:
        """Convert parsed data to ExtractionResult"""
        
        fields = []
        risks = []
        issues = []
        metrics = {}
        
        # Extract project information as fields
        project_info = data.get('project_info', {})
        for field_name, value in project_info.items():
            if value is not None:
                fields.append(ExtractedField(
                    field_name=f"project_{field_name}",
                    field_type=self._infer_field_type(field_name),
                    value=str(value),
                    confidence=0.8
                ))
        
        # Extract risks
        for risk_data in data.get('risks', []):
            try:
                risks.append(ExtractedRisk(
                    title=risk_data.get('title', 'Untitled Risk'),
                    description=risk_data.get('description', ''),
                    severity=risk_data.get('severity', 'Medium'),
                    likelihood=risk_data.get('likelihood', 'Possible'),
                    impact=risk_data.get('impact'),
                    owner=risk_data.get('owner'),
                    confidence=0.75
                ))
            except Exception as e:
                logger.warning(f"Failed to parse risk: {e}")
        
        # Extract issues
        for issue_data in data.get('issues', []):
            try:
                issues.append(ExtractedIssue(
                    title=issue_data.get('title', 'Untitled Issue'),
                    description=issue_data.get('description', ''),
                    priority=issue_data.get('priority', 'Medium'),
                    impact=issue_data.get('impact'),
                    assigned_to=issue_data.get('assigned_to'),
                    confidence=0.75
                ))
            except Exception as e:
                logger.warning(f"Failed to parse issue: {e}")
        
        # Extract metrics
        for metric_name, value in data.get('metrics', {}).items():
            try:
                metrics[metric_name] = float(value)
            except (TypeError, ValueError):
                logger.warning(f"Failed to parse metric {metric_name}: {value}")
        
        # Extract milestones as fields
        for milestone in data.get('milestones', []):
            fields.append(ExtractedField(
                field_name=f"milestone_{milestone.get('name', 'unknown')}",
                field_type='milestone',
                value=json.dumps(milestone),
                confidence=0.7
            ))
        
        return ExtractionResult(
            document_id="",  # Will be set by caller
            success=True,
            extracted_fields=fields,
            extracted_risks=risks,
            extracted_issues=issues,
            extracted_metrics=metrics,
            processing_time=0  # Will be set by caller
        )
    
    def _infer_field_type(self, field_name: str) -> str:
        """Infer field type from field name"""
        
        field_name_lower = field_name.lower()
        
        if 'date' in field_name_lower:
            return 'date'
        elif 'budget' in field_name_lower or 'cost' in field_name_lower:
            return 'currency'
        elif 'percent' in field_name_lower:
            return 'percentage'
        elif 'email' in field_name_lower:
            return 'email'
        elif 'phone' in field_name_lower:
            return 'phone'
        elif 'number' in field_name_lower or 'count' in field_name_lower:
            return 'number'
        else:
            return 'text'