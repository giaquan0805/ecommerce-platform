import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type TryOnHistoryResponse =
	components["schemas"]["TryOnHistoryResponse"];

export type TryOnResponse = components["schemas"]["TryOnResponse"];

export type PagedTryOnHistory =
	components["schemas"]["PagedResultOfTryOnHistoryResponse"];

export const tryOnHistoryApi = {
	getHistory: async (page = 1, pageSize = 10) => {
		const response = await axiosClient.get<PagedTryOnHistory>(
			"/api/ai/try-on/history",
			{
				params: {
					page,
					pageSize,
				},
			},
		);

		return response.data;
	},

	getById: async (id: number | string) => {
		const response = await axiosClient.get<TryOnResponse>(
			`/api/ai/try-on/${id}`,
		);

		return response.data;
	},

	getImage: async (url: string, signal?: AbortSignal) => {
		const response = await axiosClient.get<Blob>(url, {
			responseType: "blob",
			signal,
		});

		return response.data;
	},
};
