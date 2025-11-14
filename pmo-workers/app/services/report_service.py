from datetime import datetime
from typing import Dict, Any, List, Optional
import io
import os
from pathlib import Path

# Document generation libraries
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from pptx import Presentation
from pptx.util import Inches as PptxInches, Pt as PptxPt
from pptx.enum.text import PP_ALIGN
import openpyxl
from openpyxl.styles import Font, Fill, PatternFill, Alignment, Border, Side
from openpyxl.chart import BarChart, LineChart, Reference
from reportlab.lib.pagesizes import letter, A4
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.units import inch
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak, Image
from reportlab.lib import colors
import matplotlib.pyplot as plt
import seaborn as sns

from app.models.schemas import ProjectDashboard, Document, RiskItem, IssueItem
from app.services.storage_service import StorageService
import logging

logger = logging.getLogger(__name__)

class ReportGenerationService:
    def __init__(self):
        self.storage_service = StorageService()
        self.template_dir = Path("/app/templates")
        
    async def generate_project_report_pack(
        self,
        project_id: str,
        dashboard_data: ProjectDashboard,
        format_types: List[str] = ["docx", "xlsx", "pptx", "pdf"]
    ) -> Dict[str, str]:
        """Generate a complete report pack in multiple formats"""
        
        report_urls = {}
        timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
        
        try:
            if "docx" in format_types:
                docx_url = await self._generate_word_report(
                    project_id, dashboard_data, timestamp
                )
                report_urls["docx"] = docx_url
                
            if "xlsx" in format_types:
                xlsx_url = await self._generate_excel_report(
                    project_id, dashboard_data, timestamp
                )
                report_urls["xlsx"] = xlsx_url
                
            if "pptx" in format_types:
                pptx_url = await self._generate_powerpoint_report(
                    project_id, dashboard_data, timestamp
                )
                report_urls["pptx"] = pptx_url
                
            if "pdf" in format_types:
                pdf_url = await self._generate_pdf_report(
                    project_id, dashboard_data, timestamp
                )
                report_urls["pdf"] = pdf_url
                
            logger.info(f"Generated report pack for project {project_id}")
            return report_urls
            
        except Exception as e:
            logger.error(f"Error generating report pack: {e}")
            raise
    
    async def _generate_word_report(
        self, 
        project_id: str, 
        dashboard: ProjectDashboard,
        timestamp: str
    ) -> str:
        """Generate Word document report"""
        
        doc = Document()
        
        # Title page
        title = doc.add_heading(dashboard.projectName, 0)
        title.alignment = WD_ALIGN_PARAGRAPH.CENTER
        
        doc.add_paragraph(f"Project Code: {dashboard.projectCode}")
        doc.add_paragraph(f"Status: {dashboard.status}")
        doc.add_paragraph(f"Report Generated: {datetime.now().strftime('%B %d, %Y')}")
        
        doc.add_page_break()
        
        # Executive Summary
        doc.add_heading('Executive Summary', 1)
        
        summary_table = doc.add_table(rows=5, cols=2)
        summary_table.style = 'Light Grid Accent 1'
        
        metrics = dashboard.metrics
        summary_data = [
            ('Total Documents', f"{metrics.processedDocuments}/{metrics.totalDocuments}"),
            ('Active Risks', f"{metrics.highRisks} high / {metrics.totalRisks} total"),
            ('Open Issues', f"{metrics.openIssues}/{metrics.totalIssues}"),
            ('Days Remaining', str(metrics.daysRemaining)),
            ('Completion', f"{metrics.completionPercentage:.1f}%")
        ]
        
        for i, (label, value) in enumerate(summary_data):
            summary_table.rows[i].cells[0].text = label
            summary_table.rows[i].cells[1].text = value
        
        # Risk Section
        doc.add_heading('Risk Register', 1)
        
        if dashboard.topRisks:
            risk_table = doc.add_table(rows=1, cols=4)
            risk_table.style = 'Light Grid Accent 1'
            
            # Header
            headers = ['Title', 'Severity', 'Likelihood', 'Owner']
            for i, header in enumerate(headers):
                risk_table.rows[0].cells[i].text = header
                
            # Data rows
            for risk in dashboard.topRisks[:10]:
                row = risk_table.add_row()
                row.cells[0].text = risk.title
                row.cells[1].text = risk.severity
                row.cells[2].text = risk.likelihood
                row.cells[3].text = risk.owner or 'Unassigned'
        else:
            doc.add_paragraph('No risks identified.')
        
        # Issues Section
        doc.add_heading('Open Issues', 1)
        
        if dashboard.openIssues:
            issue_table = doc.add_table(rows=1, cols=4)
            issue_table.style = 'Light Grid Accent 1'
            
            headers = ['Title', 'Priority', 'Status', 'Assigned To']
            for i, header in enumerate(headers):
                issue_table.rows[0].cells[i].text = header
                
            for issue in dashboard.openIssues[:10]:
                row = issue_table.add_row()
                row.cells[0].text = issue.title
                row.cells[1].text = issue.priority
                row.cells[2].text = issue.status
                row.cells[3].text = issue.assignedTo or 'Unassigned'
        else:
            doc.add_paragraph('No open issues.')
        
        # Recent Documents
        doc.add_heading('Recent Documents', 1)
        
        if dashboard.recentDocuments:
            doc_table = doc.add_table(rows=1, cols=3)
            doc_table.style = 'Light Grid Accent 1'
            
            headers = ['File Name', 'Status', 'Uploaded']
            for i, header in enumerate(headers):
                doc_table.rows[0].cells[i].text = header
                
            for doc_item in dashboard.recentDocuments[:10]:
                row = doc_table.add_row()
                row.cells[0].text = doc_item.fileName
                row.cells[1].text = doc_item.status
                row.cells[2].text = doc_item.uploadedAt
        
        # Save document
        buffer = io.BytesIO()
        doc.save(buffer)
        buffer.seek(0)
        
        # Upload to storage
        filename = f"reports/{project_id}/report_{timestamp}.docx"
        url = await self.storage_service.upload_result(
            project_id,
            f"report_{timestamp}",
            buffer.read(),
            'application/vnd.openxmlformats-officedocument.wordprocessingml.document'
        )
        
        return url
    
    async def _generate_excel_report(
        self,
        project_id: str,
        dashboard: ProjectDashboard,
        timestamp: str
    ) -> str:
        """Generate Excel spreadsheet report"""
        
        wb = openpyxl.Workbook()
        
        # Summary sheet
        ws_summary = wb.active
        ws_summary.title = "Summary"
        
        # Header styling
        header_font = Font(bold=True, size=14, color="FFFFFF")
        header_fill = PatternFill(start_color="366092", end_color="366092", fill_type="solid")
        header_alignment = Alignment(horizontal="center", vertical="center")
        
        # Title
        ws_summary['A1'] = dashboard.projectName
        ws_summary['A2'] = f"Project Code: {dashboard.projectCode}"
        ws_summary['A3'] = f"Status: {dashboard.status}"
        ws_summary['A4'] = f"Report Date: {datetime.now().strftime('%Y-%m-%d')}"
        
        # Metrics section
        ws_summary['A6'] = "PROJECT METRICS"
        ws_summary['A6'].font = header_font
        ws_summary['A6'].fill = header_fill
        ws_summary.merge_cells('A6:B6')
        
        metrics_data = [
            ['Metric', 'Value'],
            ['Total Documents', dashboard.metrics.totalDocuments],
            ['Processed Documents', dashboard.metrics.processedDocuments],
            ['Total Risks', dashboard.metrics.totalRisks],
            ['High Priority Risks', dashboard.metrics.highRisks],
            ['Total Issues', dashboard.metrics.totalIssues],
            ['Open Issues', dashboard.metrics.openIssues],
            ['Days Remaining', dashboard.metrics.daysRemaining],
            ['Completion %', dashboard.metrics.completionPercentage],
        ]
        
        for row_idx, row_data in enumerate(metrics_data, start=7):
            for col_idx, value in enumerate(row_data, start=1):
                cell = ws_summary.cell(row=row_idx, column=col_idx, value=value)
                if row_idx == 7:
                    cell.font = Font(bold=True)
                    cell.fill = PatternFill(start_color="D9E1F2", end_color="D9E1F2", fill_type="solid")
        
        # Risks sheet
        ws_risks = wb.create_sheet("Risks")
        
        risk_headers = ['Title', 'Description', 'Severity', 'Likelihood', 'Score', 'Owner']
        for col_idx, header in enumerate(risk_headers, start=1):
            cell = ws_risks.cell(row=1, column=col_idx, value=header)
            cell.font = header_font
            cell.fill = header_fill
            cell.alignment = header_alignment
        
        for row_idx, risk in enumerate(dashboard.topRisks, start=2):
            ws_risks.cell(row=row_idx, column=1, value=risk.title)
            ws_risks.cell(row=row_idx, column=2, value=risk.description)
            ws_risks.cell(row=row_idx, column=3, value=risk.severity)
            ws_risks.cell(row=row_idx, column=4, value=risk.likelihood)
            ws_risks.cell(row=row_idx, column=5, value=risk.riskScore)
            ws_risks.cell(row=row_idx, column=6, value=risk.owner or 'Unassigned')
        
        # Issues sheet
        ws_issues = wb.create_sheet("Issues")
        
        issue_headers = ['Title', 'Description', 'Priority', 'Status', 'Days Open', 'Assigned To']
        for col_idx, header in enumerate(issue_headers, start=1):
            cell = ws_issues.cell(row=1, column=col_idx, value=header)
            cell.font = header_font
            cell.fill = header_fill
            cell.alignment = header_alignment
        
        for row_idx, issue in enumerate(dashboard.openIssues, start=2):
            ws_issues.cell(row=row_idx, column=1, value=issue.title)
            ws_issues.cell(row=row_idx, column=2, value=issue.description)
            ws_issues.cell(row=row_idx, column=3, value=issue.priority)
            ws_issues.cell(row=row_idx, column=4, value=issue.status)
            ws_issues.cell(row=row_idx, column=5, value=issue.daysOpen)
            ws_issues.cell(row=row_idx, column=6, value=issue.assignedTo or 'Unassigned')
        
        # Add charts if we have metric trends
        if dashboard.metricTrends:
            ws_charts = wb.create_sheet("Charts")
            
            # Add trend data
            for col_idx, trend in enumerate(dashboard.metricTrends, start=1):
                ws_charts.cell(row=1, column=col_idx*2-1, value=trend.metricName)
                ws_charts.cell(row=1, column=col_idx*2, value="Value")
                
                for row_idx, point in enumerate(trend.dataPoints, start=2):
                    ws_charts.cell(row=row_idx, column=col_idx*2-1, value=point.date)
                    ws_charts.cell(row=row_idx, column=col_idx*2, value=point.value)
            
            # Create a line chart
            chart = LineChart()
            chart.title = "Metric Trends"
            chart.style = 13
            chart.y_axis.title = 'Value'
            chart.x_axis.title = 'Date'
            
            # Add data to chart (simplified for first trend)
            if dashboard.metricTrends:
                data = Reference(ws_charts, min_col=2, min_row=1, max_row=len(dashboard.metricTrends[0].dataPoints)+1)
                chart.add_data(data, titles_from_data=True)
                ws_charts.add_chart(chart, "E5")
        
        # Auto-adjust column widths
        for ws in [ws_summary, ws_risks, ws_issues]:
            for column_cells in ws.columns:
                length = max(len(str(cell.value or '')) for cell in column_cells)
                ws.column_dimensions[column_cells[0].column_letter].width = min(length + 2, 50)
        
        # Save workbook
        buffer = io.BytesIO()
        wb.save(buffer)
        buffer.seek(0)
        
        # Upload to storage
        filename = f"reports/{project_id}/report_{timestamp}.xlsx"
        url = await self.storage_service.upload_result(
            project_id,
            f"report_{timestamp}",
            buffer.read(),
            'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'
        )
        
        return url
    
    async def _generate_powerpoint_report(
        self,
        project_id: str,
        dashboard: ProjectDashboard,
        timestamp: str
    ) -> str:
        """Generate PowerPoint presentation report"""
        
        prs = Presentation()
        
        # Title slide
        title_slide_layout = prs.slide_layouts[0]
        slide = prs.slides.add_slide(title_slide_layout)
        title = slide.shapes.title
        subtitle = slide.placeholders[1]
        
        title.text = dashboard.projectName
        subtitle.text = f"Project Status Report\n{datetime.now().strftime('%B %d, %Y')}"
        
        # Executive Summary slide
        bullet_slide_layout = prs.slide_layouts[1]
        slide = prs.slides.add_slide(bullet_slide_layout)
        shapes = slide.shapes
        title_shape = shapes.title
        body_shape = shapes.placeholders[1]
        
        title_shape.text = "Executive Summary"
        
        tf = body_shape.text_frame
        tf.text = f"Project Code: {dashboard.projectCode}"
        
        p = tf.add_paragraph()
        p.text = f"Status: {dashboard.status}"
        
        p = tf.add_paragraph()
        p.text = f"Completion: {dashboard.metrics.completionPercentage:.1f}%"
        
        p = tf.add_paragraph()
        p.text = f"Days Remaining: {dashboard.metrics.daysRemaining}"
        
        # Metrics slide
        slide = prs.slides.add_slide(bullet_slide_layout)
        title = slide.shapes.title
        title.text = "Key Metrics"
        
        # Add table for metrics
        rows = 4
        cols = 2
        left = PptxInches(1)
        top = PptxInches(2)
        width = PptxInches(8)
        height = PptxInches(3)
        
        table = slide.shapes.add_table(rows, cols, left, top, width, height).table
        
        # Set column widths
        table.columns[0].width = PptxInches(3)
        table.columns[1].width = PptxInches(5)
        
        # Add data
        metrics_data = [
            ('Documents Processed', f"{dashboard.metrics.processedDocuments}/{dashboard.metrics.totalDocuments}"),
            ('Active Risks', f"{dashboard.metrics.totalRisks} ({dashboard.metrics.highRisks} high)"),
            ('Open Issues', f"{dashboard.metrics.openIssues}/{dashboard.metrics.totalIssues}"),
            ('Budget Status', f"${dashboard.metrics.budget:,.0f}" if dashboard.metrics.budget else "N/A")
        ]
        
        for row_idx, (label, value) in enumerate(metrics_data):
            table.cell(row_idx, 0).text = label
            table.cell(row_idx, 1).text = value
        
        # Risk slide
        slide = prs.slides.add_slide(bullet_slide_layout)
        title = slide.shapes.title
        body = slide.placeholders[1]
        
        title.text = "Top Risks"
        
        tf = body.text_frame
        
        for i, risk in enumerate(dashboard.topRisks[:5], 1):
            if i == 1:
                tf.text = f"• {risk.title} ({risk.severity})"
            else:
                p = tf.add_paragraph()
                p.text = f"• {risk.title} ({risk.severity})"
                p.level = 0
        
        # Issues slide
        slide = prs.slides.add_slide(bullet_slide_layout)
        title = slide.shapes.title
        body = slide.placeholders[1]
        
        title.text = "Open Issues"
        
        tf = body.text_frame
        
        for i, issue in enumerate(dashboard.openIssues[:5], 1):
            if i == 1:
                tf.text = f"• {issue.title} ({issue.priority})"
            else:
                p = tf.add_paragraph()
                p.text = f"• {issue.title} ({issue.priority})"
                p.level = 0
        
        # Next Steps slide
        slide = prs.slides.add_slide(bullet_slide_layout)
        title = slide.shapes.title
        body = slide.placeholders[1]
        
        title.text = "Next Steps"
        
        tf = body.text_frame
        tf.text = "• Review and mitigate high-priority risks"
        
        p = tf.add_paragraph()
        p.text = "• Address critical open issues"
        p.level = 0
        
        p = tf.add_paragraph()
        p.text = "• Continue document processing and analysis"
        p.level = 0
        
        p = tf.add_paragraph()
        p.text = "• Update project timeline and milestones"
        p.level = 0
        
        # Save presentation
        buffer = io.BytesIO()
        prs.save(buffer)
        buffer.seek(0)
        
        # Upload to storage
        filename = f"reports/{project_id}/report_{timestamp}.pptx"
        url = await self.storage_service.upload_result(
            project_id,
            f"report_{timestamp}",
            buffer.read(),
            'application/vnd.openxmlformats-officedocument.presentationml.presentation'
        )
        
        return url
    
    async def _generate_pdf_report(
        self,
        project_id: str,
        dashboard: ProjectDashboard,
        timestamp: str
    ) -> str:
        """Generate PDF report"""
        
        buffer = io.BytesIO()
        doc = SimpleDocTemplate(buffer, pagesize=letter)
        
        # Container for the 'Flowable' objects
        elements = []
        
        # Styles
        styles = getSampleStyleSheet()
        title_style = ParagraphStyle(
            'CustomTitle',
            parent=styles['Heading1'],
            fontSize=24,
            textColor=colors.HexColor('#1e40af'),
            spaceAfter=30,
            alignment=1  # Center
        )
        
        heading_style = ParagraphStyle(
            'CustomHeading',
            parent=styles['Heading2'],
            fontSize=16,
            textColor=colors.HexColor('#1e40af'),
            spaceAfter=12,
        )
        
        # Title
        elements.append(Paragraph(dashboard.projectName, title_style))
        elements.append(Paragraph(f"Project Code: {dashboard.projectCode}", styles['Normal']))
        elements.append(Paragraph(f"Status Report - {datetime.now().strftime('%B %d, %Y')}", styles['Normal']))
        elements.append(Spacer(1, 0.5*inch))
        
        # Executive Summary
        elements.append(Paragraph("Executive Summary", heading_style))
        
        summary_data = [
            ['Metric', 'Value'],
            ['Total Documents', f"{dashboard.metrics.processedDocuments}/{dashboard.metrics.totalDocuments}"],
            ['Active Risks', f"{dashboard.metrics.highRisks} high / {dashboard.metrics.totalRisks} total"],
            ['Open Issues', f"{dashboard.metrics.openIssues}/{dashboard.metrics.totalIssues}"],
            ['Days Remaining', str(dashboard.metrics.daysRemaining)],
            ['Completion', f"{dashboard.metrics.completionPercentage:.1f}%"]
        ]
        
        summary_table = Table(summary_data, colWidths=[2*inch, 3*inch])
        summary_table.setStyle(TableStyle([
            ('BACKGROUND', (0, 0), (-1, 0), colors.grey),
            ('TEXTCOLOR', (0, 0), (-1, 0), colors.whitesmoke),
            ('ALIGN', (0, 0), (-1, -1), 'CENTER'),
            ('FONTNAME', (0, 0), (-1, 0), 'Helvetica-Bold'),
            ('FONTSIZE', (0, 0), (-1, 0), 12),
            ('BOTTOMPADDING', (0, 0), (-1, 0), 12),
            ('BACKGROUND', (0, 1), (-1, -1), colors.beige),
            ('GRID', (0, 0), (-1, -1), 1, colors.black),
        ]))
        
        elements.append(summary_table)
        elements.append(Spacer(1, 0.3*inch))
        
        # Risk Register
        elements.append(Paragraph("Risk Register", heading_style))
        
        if dashboard.topRisks:
            risk_data = [['Title', 'Severity', 'Likelihood', 'Score']]
            for risk in dashboard.topRisks[:10]:
                risk_data.append([
                    risk.title[:30] + '...' if len(risk.title) > 30 else risk.title,
                    risk.severity,
                    risk.likelihood,
                    str(risk.riskScore)
                ])
            
            risk_table = Table(risk_data, colWidths=[2.5*inch, 1*inch, 1*inch, 0.8*inch])
            risk_table.setStyle(TableStyle([
                ('BACKGROUND', (0, 0), (-1, 0), colors.grey),
                ('TEXTCOLOR', (0, 0), (-1, 0), colors.whitesmoke),
                ('ALIGN', (0, 0), (-1, -1), 'CENTER'),
                ('FONTNAME', (0, 0), (-1, 0), 'Helvetica-Bold'),
                ('FONTSIZE', (0, 0), (-1, -1), 10),
                ('BOTTOMPADDING', (0, 0), (-1, 0), 12),
                ('GRID', (0, 0), (-1, -1), 1, colors.black),
            ]))
            
            elements.append(risk_table)
        else:
            elements.append(Paragraph("No risks identified.", styles['Normal']))
        
        elements.append(PageBreak())
        
        # Open Issues
        elements.append(Paragraph("Open Issues", heading_style))
        
        if dashboard.openIssues:
            issue_data = [['Title', 'Priority', 'Status', 'Days Open']]
            for issue in dashboard.openIssues[:10]:
                issue_data.append([
                    issue.title[:30] + '...' if len(issue.title) > 30 else issue.title,
                    issue.priority,
                    issue.status,
                    str(issue.daysOpen)
                ])
            
            issue_table = Table(issue_data, colWidths=[2.5*inch, 1*inch, 1*inch, 1*inch])
            issue_table.setStyle(TableStyle([
                ('BACKGROUND', (0, 0), (-1, 0), colors.grey),
                ('TEXTCOLOR', (0, 0), (-1, 0), colors.whitesmoke),
                ('ALIGN', (0, 0), (-1, -1), 'CENTER'),
                ('FONTNAME', (0, 0), (-1, 0), 'Helvetica-Bold'),
                ('FONTSIZE', (0, 0), (-1, -1), 10),
                ('BOTTOMPADDING', (0, 0), (-1, 0), 12),
                ('GRID', (0, 0), (-1, -1), 1, colors.black),
            ]))
            
            elements.append(issue_table)
        else:
            elements.append(Paragraph("No open issues.", styles['Normal']))
        
        # Build PDF
        doc.build(elements)
        buffer.seek(0)
        
        # Upload to storage
        filename = f"reports/{project_id}/report_{timestamp}.pdf"
        url = await self.storage_service.upload_result(
            project_id,
            f"report_{timestamp}",
            buffer.read(),
            'application/pdf'
        )
        
        return url