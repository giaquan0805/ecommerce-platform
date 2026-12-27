import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type PagedPaymentResponse =
	components["schemas"]["PagedResultOfAdminPaymentListResponse"];

type PaymentDetailResponse =
	components["schemas"]["AdminPaymentDetailResponse"];

interface PaymentQuery {
	Page: number;
	PageSize: number;
	ShopId?: string;
	Status?: number;
	Method?: number;
	FromDate?: string;
	ToDate?: string;
}

export const adminPaymentApi = {
	getPayments: async (params: PaymentQuery) => {
		const response = await axiosClient.get<PagedPaymentResponse>(
			"/api/admin/payments",
			{ params },
		);

		return response.data;
	},

	getPaymentById: async (id: string) => {
		const response = await axiosClient.get<PaymentDetailResponse>(
			`/api/admin/payments/${id}`,
		);

		return response.data;
	},
};
