# pmo-workers/celery_app.py
from celery import Celery
from kombu import Exchange, Queue
import os
from dotenv import load_dotenv

load_dotenv()

# Celery configuration
app = Celery('pmo_workers')

app.conf.update(
    broker_url=os.getenv('CELERY_BROKER_URL', 'amqp://guest:guest@localhost:5672//'),
    result_backend=os.getenv('CELERY_RESULT_BACKEND', 'redis://localhost:6379/0'),
    
    task_serializer='json',
    accept_content=['json'],
    result_serializer='json',
    timezone='UTC',
    enable_utc=True,
    
    # Task routing
    task_routes={
        'workers.document.*': {'queue': 'document_processing'},
        'workers.email.*': {'queue': 'email_notifications'},
        'workers.report.*': {'queue': 'report_generation'},
    },
    
    # Queue configuration
    task_queues=(
        Queue('document_processing', Exchange('pmo', type='topic'), routing_key='document.#'),
        Queue('email_notifications', Exchange('pmo', type='topic'), routing_key='email.#'),
        Queue('report_generation', Exchange('pmo', type='topic'), routing_key='report.#'),
    ),
    
    # Retry configuration
    task_annotations={
        '*': {
            'rate_limit': '10/s',
            'max_retries': 3,
            'default_retry_delay': 60,
        }
    },
    
    # Worker configuration
    worker_prefetch_multiplier=4,
    worker_max_tasks_per_child=1000,
    worker_disable_rate_limits=False,
)

# Auto-discover tasks
app.autodiscover_tasks(['workers.tasks'])