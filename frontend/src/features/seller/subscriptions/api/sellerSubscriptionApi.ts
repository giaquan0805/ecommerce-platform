import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

export type AIPackageResponse = components["schemas"]["AIPackageResponse"];

export type AISubscriptionResponse =
	components["schemas"]["AISubscriptionResponse"];

type PagedSubscriptions =
	components["schemas"]["PagedResultOfAISubscriptionResponse"];

type CreateAISubscriptionRequest =
	components["schemas"]["CreateAISubscriptionRequest"];

const getBaseUrl = (shopId: string) =>
	`/api/seller/shops/${shopId}/ai/subscriptions`;

export const sellerSubscriptionApi = {
	getPackages: async () => {
		const response =
			await axiosClient.get<AIPackageResponse[]>("/api/ai/packages");

		return response.data;
	},

	getCurrentSubscription: async (shopId: string) => {
		const response = await axiosClient.get<AISubscriptionResponse | null>(
			`${getBaseUrl(shopId)}/current`,
		);

		return response.data;
	},

	getSubscriptions: async (shopId: string, page: number, pageSize: number) => {
		const response = await axiosClient.get<PagedSubscriptions>(
			getBaseUrl(shopId),
			{
				params: {
					Page: page,
					PageSize: pageSize,
				},
			},
		);

		return response.data;
	},

	createSubscription: async (
		shopId: string,
		request: CreateAISubscriptionRequest,
	) => {
		const response = await axiosClient.post<AISubscriptionResponse>(
			getBaseUrl(shopId),
			request,
		);

		return response.data;
	},

	cancelSubscription: async (shopId: string, id: string) => {
		await axiosClient.patch(`${getBaseUrl(shopId)}/${id}/cancel`);
	},

	getSubscriptionById: async (shopId: string, id: string) => {
		const response = await axiosClient.get<AISubscriptionResponse>(
			`${getBaseUrl(shopId)}/${id}`,
		);

		return response.data;
	},

	createPaymentLink: async (shopId: string, id: string) => {
		await axiosClient.post(`${getBaseUrl(shopId)}/${id}/payment-link`);

		const response = await axiosClient.get<AISubscriptionResponse>(
			`${getBaseUrl(shopId)}/${id}`,
		);

		return response.data;
	},
};
