import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type CheckoutPreviewRequest =
	components["schemas"]["CheckoutPreviewRequest"];

export type CheckoutPreviewResponse =
	components["schemas"]["CheckoutPreviewResponse"];

export type CreateCheckoutRequest =
	components["schemas"]["CreateCheckoutRequest"];

export type CheckoutResponse = components["schemas"]["CheckoutResponse"];

export const previewCheckout = async (request: CheckoutPreviewRequest) => {
	const response = await axiosClient.post<CheckoutPreviewResponse>(
		"/api/checkout/preview",
		request,
	);

	return response.data;
};

export const createCheckout = async (request: CreateCheckoutRequest) => {
	const response = await axiosClient.post<CheckoutResponse>(
		"/api/checkout",
		request,
	);

	return response.data;
};
