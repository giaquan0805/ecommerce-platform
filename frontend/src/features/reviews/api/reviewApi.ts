import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type CreateReviewRequest = components["schemas"]["CreateReviewRequest"];

export type UpdateReviewRequest = components["schemas"]["UpdateReviewRequest"];

export type CustomerReviewResponse =
	components["schemas"]["CustomerReviewResponse"];

export type ReviewResponse = components["schemas"]["ReviewResponse"];

export type PagedReviews = components["schemas"]["PagedResultOfReviewResponse"];

export const reviewApi = {
	create: async (request: CreateReviewRequest) => {
		const response = await axiosClient.post<CustomerReviewResponse>(
			"/api/reviews",
			request,
		);

		return response.data;
	},

	update: async (id: number | string, request: UpdateReviewRequest) => {
		const response = await axiosClient.put<CustomerReviewResponse>(
			`/api/reviews/${id}`,
			request,
		);

		return response.data;
	},

	getMyReview: async (id: number | string) => {
		const response = await axiosClient.get<CustomerReviewResponse>(
			`/api/reviews/me/${id}`,
		);

		return response.data;
	},

	getProductReviews: async (
		productId: number | string,
		page = 1,
		rating?: number,
	) => {
		const response = await axiosClient.get<PagedReviews>(
			`/api/products/${productId}/reviews`,
			{
				params: {
					page,
					pageSize: 10,
					rating,
				},
			},
		);

		return response.data;
	},
};
