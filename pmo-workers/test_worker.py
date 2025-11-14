#!/usr/bin/env python
"""Test script for PMO OCR Worker"""

import asyncio
import httpx
import json
from pathlib import Path
import base64

API_URL = "http://localhost:8000"

async def test_health():
    """Test health endpoint"""
    async with httpx.AsyncClient() as client:
        response = await client.get(f"{API_URL}/health")
        print(f"Health Check: {response.status_code}")
        print(json.dumps(response.json(), indent=2))

async def test_process_document():
    """Test document processing"""
    
    # Create a test PDF file
    test_pdf_path = Path("test_document.pdf")
    
    request_data = {
        "document_id": "test-doc-001",
        "blob_uri": "minio://pmo-documents/test/test_document.pdf",
        "document_type": "PDF",
        "project_id": "test-project-001"
    }
    
    async with httpx.AsyncClient() as client:
        response = await client.post(
            f"{API_URL}/api/process",
            json=request_data
        )
        print(f"Process Document: {response.status_code}")
        print(json.dumps(response.json(), indent=2))
        
        if response.status_code == 202:
            task_id = response.json()["task_id"]
            
            # Check task status
            await asyncio.sleep(5)
            status_response = await client.get(f"{API_URL}/api/tasks/{task_id}")
            print(f"Task Status: {status_response.status_code}")
            print(json.dumps(status_response.json(), indent=2))

async def main():
    print("Testing PMO OCR Worker...")
    print("-" * 50)
    
    await test_health()
    print("-" * 50)
    
    await test_process_document()

if __name__ == "__main__":
    asyncio.run(main())