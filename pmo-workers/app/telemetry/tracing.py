from opentelemetry import trace, metrics
from opentelemetry.sdk.trace import TracerProvider
from opentelemetry.sdk.trace.export import BatchSpanProcessor
from opentelemetry.sdk.metrics import MeterProvider
from opentelemetry.sdk.resources import Resource, SERVICE_NAME, SERVICE_VERSION
from opentelemetry.exporter.otlp.proto.grpc.trace_exporter import OTLPSpanExporter
from opentelemetry.exporter.otlp.proto.grpc.metric_exporter import OTLPMetricExporter
from opentelemetry.instrumentation.fastapi import FastAPIInstrumentor
from opentelemetry.instrumentation.celery import CeleryInstrumentor
from opentelemetry.instrumentation.redis import RedisInstrumentor
from opentelemetry.instrumentation.requests import RequestsInstrumentor
from opentelemetry.sdk.metrics.export import PeriodicExportingMetricReader
import logging

from app.config import settings

logger = logging.getLogger(__name__)

def setup_telemetry(app_name: str = "pmo-worker", app_version: str = "1.0.0"):
    """Setup OpenTelemetry tracing and metrics"""
    
    # Configure resource
    resource = Resource.create({
        SERVICE_NAME: app_name,
        SERVICE_VERSION: app_version,
        "environment": settings.environment,
        "deployment": "docker",
    })
    
    # Setup tracing
    if settings.otlp_endpoint:
        tracer_provider = TracerProvider(resource=resource)
        
        otlp_exporter = OTLPSpanExporter(
            endpoint=settings.otlp_endpoint,
            insecure=True,
        )
        
        span_processor = BatchSpanProcessor(otlp_exporter)
        tracer_provider.add_span_processor(span_processor)
        
        trace.set_tracer_provider(tracer_provider)
        
        logger.info(f"OpenTelemetry tracing configured with endpoint: {settings.otlp_endpoint}")
    
    # Setup metrics
    if settings.otlp_endpoint:
        metric_reader = PeriodicExportingMetricReader(
            exporter=OTLPMetricExporter(
                endpoint=settings.otlp_endpoint,
                insecure=True,
            ),
            export_interval_millis=60000,
        )
        
        meter_provider = MeterProvider(
            resource=resource,
            metric_readers=[metric_reader],
        )
        
        metrics.set_meter_provider(meter_provider)
        
        logger.info(f"OpenTelemetry metrics configured with endpoint: {settings.otlp_endpoint}")
    
    # Instrument libraries
    FastAPIInstrumentor.instrument()
    CeleryInstrumentor.instrument()
    RedisInstrumentor.instrument()
    RequestsInstrumentor.instrument()
    
    logger.info("OpenTelemetry instrumentation completed")

def get_tracer(name: str = __name__) -> trace.Tracer:
    """Get a tracer instance"""
    return trace.get_tracer(name)

def get_meter(name: str = __name__) -> metrics.Meter:
    """Get a meter instance"""
    return metrics.get_meter(name)

# Custom metrics
meter = get_meter("pmo.worker.metrics")

documents_processed_counter = meter.create_counter(
    name="pmo.worker.documents.processed",
    description="Number of documents processed",
    unit="documents",
)

ocr_duration_histogram = meter.create_histogram(
    name="pmo.worker.ocr.duration",
    description="OCR processing duration",
    unit="seconds",
)

extraction_duration_histogram = meter.create_histogram(
    name="pmo.worker.extraction.duration",
    description="LLM extraction duration",
    unit="seconds",
)