import axiosClient from "../../../../shared/api/axiosClient";
import type { components } from "../../../../shared/api/schema";

type PaymentListResponse =
	components["schemas"]["PagedResultOfPaymentListResponse"];

type PaymentDetailResponse = components["schemas"]["PaymentDetailResponse"];

interface PaymentQuery {
	Page: number;
	PageSize: number;
	Status?: number;
	Method?: number;
}

export const sellerPaymentApi = {
	getPayments: async (shopId: string, params: PaymentQuery) => {
		const response = await axiosClient.get<PaymentListResponse>(
			`/api/seller/shops/${shopId}/payments`,
			{ params },
		);

		return response.data;
	},

	getPaymentById: async (shopId: string, id: string) => {
		const response = await axiosClient.get<PaymentDetailResponse>(
			`/api/seller/shops/${shopId}/payments/${id}`,
		);

		return response.data;
	},
};
