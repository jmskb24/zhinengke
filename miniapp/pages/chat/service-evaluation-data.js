// 服务评价摘要缓存。接入后端后，提交仍由接口完成，缓存用于返回客服页时展示完成卡片。
export const DEMO_SERVICE_EVALUATION_STORAGE_KEY = 'demo-service-evaluations';

export function loadDemoServiceEvaluations() {
  const value = uni.getStorageSync(DEMO_SERVICE_EVALUATION_STORAGE_KEY);
  return Array.isArray(value) ? value : [];
}

export function saveDemoServiceEvaluations(items) {
  uni.setStorageSync(DEMO_SERVICE_EVALUATION_STORAGE_KEY, items);
}

export function saveDemoServiceEvaluation(data) {
  const records = loadDemoServiceEvaluations();
  const record = {
    id: `demo-service-evaluation-${Date.now()}`,
    createTime: Date.now(),
    ...data,
  };
  const existingIndex = records.findIndex(
    (item) => `${item.conversationId}` === `${record.conversationId}`,
  );
  if (existingIndex >= 0) records.splice(existingIndex, 1);
  records.unshift(record);
  saveDemoServiceEvaluations(records);
  return record;
}

export function getDemoServiceEvaluation(conversationId) {
  return loadDemoServiceEvaluations().find(
    (item) => `${item.conversationId}` === `${conversationId}`,
  );
}

export const loadServiceEvaluations = loadDemoServiceEvaluations;
export const saveServiceEvaluationResult = saveDemoServiceEvaluation;
export const getServiceEvaluationResult = getDemoServiceEvaluation;
