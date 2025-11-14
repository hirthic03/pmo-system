import React, { useEffect } from 'react';
import { useParams } from 'react-router-dom';
import { useProjectDashboard } from '@/hooks/useProjectDashboard';
import { MetricsCard } from '@/components/Dashboard/MetricsCard';
import { DocumentUpload } from '@/components/Documents/DocumentUpload';
import {
  DocumentTextIcon,
  ExclamationTriangleIcon,
  ClipboardDocumentListIcon,
  CurrencyDollarIcon,
} from '@heroicons/react/24/outline';
import { Line } from 'react-chartjs-2';
import {
  Chart as ChartJS,
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  Title,
  Tooltip,
  Legend,
} from 'chart.js';

ChartJS.register(
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  Title,
  Tooltip,
  Legend
);

export const ProjectDashboard: React.FC = () => {
  const { projectId } = useParams<{ projectId: string }>();
  const { data: dashboard, isLoading, error, refetch } = useProjectDashboard(projectId!);

  if (isLoading) {
    return (
      <div className="flex h-64 items-center justify-center">
        <div className="h-12 w-12 animate-spin rounded-full border-4 border-primary-500 border-t-transparent" />
      </div>
    );
  }

  if (error || !dashboard) {
    return (
      <div className="rounded-lg bg-red-50 p-4 text-red-600">
        Failed to load dashboard
      </div>
    );
  }

  const chartData = {
    labels: dashboard.metricTrends[0]?.dataPoints.map(d => 
      new Date(d.date).toLocaleDateString()
    ) || [],
    datasets: dashboard.metricTrends.map((trend, index) => ({
      label: trend.metricName,
      data: trend.dataPoints.map(d => d.value),
      borderColor: `hsl(${index * 60}, 70%, 50%)`,
      backgroundColor: `hsla(${index * 60}, 70%, 50%, 0.1)`,
      tension: 0.3,
    })),
  };

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="rounded-lg bg-white p-6 shadow">
        <h1 className="text-2xl font-bold text-gray-900">
          {dashboard.projectName}
        </h1>
        <p className="mt-1 text-sm text-gray-500">
          Project Code: {dashboard.projectCode} | Status: {dashboard.status}
        </p>
      </div>

      {/* Metrics Grid */}
      <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-4">
        <MetricsCard
          title="Documents"
          value={dashboard.metrics.processedDocuments}
          subtitle={`of ${dashboard.metrics.totalDocuments} total`}
          icon={<DocumentTextIcon className="h-6 w-6" />}
          color="blue"
        />
        
        <MetricsCard
          title="Active Risks"
          value={dashboard.metrics.totalRisks}
          subtitle={`${dashboard.metrics.highRisks} high priority`}
          icon={<ExclamationTriangleIcon className="h-6 w-6" />}
          color={dashboard.metrics.highRisks > 0 ? 'red' : 'green'}
        />
        
        <MetricsCard
          title="Open Issues"
          value={dashboard.metrics.openIssues}
          subtitle={`of ${dashboard.metrics.totalIssues} total`}
          icon={<ClipboardDocumentListIcon className="h-6 w-6" />}
          color="yellow"
        />
        
        <MetricsCard
          title="Completion"
          value={`${Math.round(dashboard.metrics.completionPercentage)}%`}
          subtitle={`${dashboard.metrics.daysRemaining} days remaining`}
          icon={<CurrencyDollarIcon className="h-6 w-6" />}
          color="green"
        />
      </div>

      {/* Charts and Tables */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
        {/* Trends Chart */}
        {dashboard.metricTrends.length > 0 && (
          <div className="rounded-lg bg-white p-6 shadow">
            <h2 className="mb-4 text-lg font-semibold">Metric Trends</h2>
            <Line data={chartData} options={{ responsive: true }} />
          </div>
        )}

        {/* Top Risks */}
        <div className="rounded-lg bg-white p-6 shadow">
          <h2 className="mb-4 text-lg font-semibold">Top Risks</h2>
          <div className="space-y-3">
            {dashboard.topRisks.map((risk) => (
              <div key={risk.id} className="rounded border p-3">
                <div className="flex items-start justify-between">
                  <div>
                    <p className="font-medium">{risk.title}</p>
                    <p className="mt-1 text-sm text-gray-600">
                      {risk.description}
                    </p>
                  </div>
                  <span className={`
                    rounded px-2 py-1 text-xs font-medium
                    ${risk.severity === 'Critical' ? 'bg-red-100 text-red-800' :
                      risk.severity === 'High' ? 'bg-orange-100 text-orange-800' :
                      risk.severity === 'Medium' ? 'bg-yellow-100 text-yellow-800' :
                      'bg-green-100 text-green-800'}
                  `}>
                    {risk.severity}
                  </span>
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>

      {/* Document Upload */}
      <div className="rounded-lg bg-white p-6 shadow">
        <h2 className="mb-4 text-lg font-semibold">Upload Documents</h2>
        <DocumentUpload 
          projectId={projectId!} 
          onUploadComplete={refetch}
        />
      </div>

      {/* Recent Documents */}
      <div className="rounded-lg bg-white p-6 shadow">
        <h2 className="mb-4 text-lg font-semibold">Recent Documents</h2>
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-gray-200">
            <thead>
              <tr>
                <th className="px-4 py-2 text-left text-xs font-medium uppercase text-gray-500">
                  File Name
                </th>
                <th className="px-4 py-2 text-left text-xs font-medium uppercase text-gray-500">
                  Status
                </th>
                <th className="px-4 py-2 text-left text-xs font-medium uppercase text-gray-500">
                  Uploaded
                </th>
                <th className="px-4 py-2 text-left text-xs font-medium uppercase text-gray-500">
                  Fields
                </th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-200">
              {dashboard.recentDocuments.map((doc) => (
                <tr key={doc.id}>
                  <td className="px-4 py-2 text-sm">{doc.fileName}</td>
                  <td className="px-4 py-2">
                    <span className={`
                      inline-flex rounded-full px-2 py-1 text-xs font-medium
                      ${doc.status === 'Processed' ? 'bg-green-100 text-green-800' :
                        doc.status === 'Processing' ? 'bg-blue-100 text-blue-800' :
                        doc.status === 'Failed' ? 'bg-red-100 text-red-800' :
                        'bg-gray-100 text-gray-800'}
                    `}>
                      {doc.status}
                    </span>
                  </td>
                  <td className="px-4 py-2 text-sm text-gray-500">
                    {new Date(doc.uploadedAt).toLocaleDateString()}
                  </td>
                  <td className="px-4 py-2 text-sm">
                    {doc.extractedFieldsCount}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
};