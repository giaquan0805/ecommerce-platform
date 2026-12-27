import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type AdminAISubscriptionResponse =
	components["schemas"]["AdminAISubscriptionResponse"];

type PagedSubscriptionResponse =
	components["schemas"]["PagedResultOfAdminAISubscriptionResponse"];

interface SubscriptionQuery {
	Page: number;
	PageSize: number;
	ShopId?: string;
	Status?: number;
	PaymentStatus?: number;
	AIPackageId?: string;
	FromDate?: string;
	ToDate?: string;
}

export const adminAISubscriptionApi = {
	getSubscriptions: async (params: SubscriptionQuery) => {
		const response = await axiosClient.get<PagedSubscriptionResponse>(
			"/api/admin/ai/subscriptions",
			{ params },
		);

		return response.data;
	},

	getSubscriptionById: async (id: string) => {
		const response = await axiosClient.get<AdminAISubscriptionResponse>(
			`/api/admin/ai/subscriptions/${id}`,
		);

		return response.data;
	},

	confirmPayment: async (id: string) => {
		await axiosClient.patch(
			`/api/admin/ai/subscriptions/${id}/confirm-payment`,
		);
	},

	rejectPayment: async (id: string, reason: string) => {
		await axiosClient.patch(
			`/api/admin/ai/subscriptions/${id}/reject-payment`,
			{ reason },
		);
	},
};
