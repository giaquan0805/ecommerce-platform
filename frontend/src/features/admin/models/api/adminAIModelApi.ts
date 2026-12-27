import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type AdminAIModelResponse = components["schemas"]["AdminAIModelResponse"];

type CreateAIModelRequest = components["schemas"]["CreateAIModelRequest"];

type UpdateAIModelRequest = components["schemas"]["UpdateAIModelRequest"];

export const adminAIModelApi = {
	getModels: async () => {
		const response = await axiosClient.get<AdminAIModelResponse[]>(
			"/api/admin/ai/models",
		);

		return response.data;
	},

	getModelById: async (id: string) => {
		const response = await axiosClient.get<AdminAIModelResponse>(
			`/api/admin/ai/models/${id}`,
		);

		return response.data;
	},

	createModel: async (request: CreateAIModelRequest) => {
		const response = await axiosClient.post<AdminAIModelResponse>(
			"/api/admin/ai/models",
			request,
		);

		return response.data;
	},

	updateModel: async (id: string, request: UpdateAIModelRequest) => {
		const response = await axiosClient.put<AdminAIModelResponse>(
			`/api/admin/ai/models/${id}`,
			request,
		);

		return response.data;
	},

	activateModel: async (id: string) => {
		await axiosClient.patch(`/api/admin/ai/models/${id}/activate`);
	},

	deactivateModel: async (id: string) => {
		await axiosClient.patch(`/api/admin/ai/models/${id}/deactivate`);
	},
};
