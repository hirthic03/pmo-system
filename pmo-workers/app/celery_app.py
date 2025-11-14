from celery import Celery
from celery.signals import task_prerun, task_postrun, task_failure
import logging
from app.config import settings

logger = logging.getLogger(__name__)

# Create Celery app
celery_app = Celery(
    'pmo_ocr_worker',
    broker=settings.celery_broker_url,
    backend=settings.celery_result_backend,
    include=['app.tasks.ocr_tasks', 'app.tasks.extraction_tasks']
)

# Celery configuration
celery_app.conf.update(
    task_serializer='json',
    accept_content=['json'],
    result_serializer='json',
    timezone='UTC',
    enable_utc=True,
    task_default_queue=settings.celery_task_default_queue,
    task_default_exchange=settings.celery_task_default_queue,
    task_default_routing_key=settings.celery_task_default_queue,
    task_acks_late=True,
    task_reject_on_worker_lost=True,
    task_track_started=True,
    task_time_limit=settings.ollama_timeout + 60,
    task_soft_time_limit=settings.ollama_timeout,
    worker_prefetch_multiplier=1,
    worker_max_tasks_per_child=100,
    result_expires=3600,
)

# Task routing
celery_app.conf.task_routes = {
    'app.tasks.ocr_tasks.*': {'queue': 'ocr_queue'},
    'app.tasks.extraction_tasks.*': {'queue': 'extraction_queue'},
}

# Retry configuration
celery_app.conf.task_annotations = {
    '*': {
        'max_retries': settings.max_retries,
        'default_retry_delay': settings.retry_delay,
    }
}

# Signal handlers
@task_prerun.connect
def task_prerun_handler(task_id, task, *args, **kwargs):
    logger.info(f"Task {task.name} [{task_id}] started")

@task_postrun.connect
def task_postrun_handler(task_id, task, *args, **kwargs):
    logger.info(f"Task {task.name} [{task_id}] completed")

@task_failure.connect
def task_failure_handler(task_id, exception, traceback, *args, **kwargs):
    logger.error(f"Task [{task_id}] failed: {exception}")