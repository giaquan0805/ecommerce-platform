import axiosClient from "../../../shared/api/axiosClient";
import type { components } from "../../../shared/api/schema";

export type TryOnResponse = components["schemas"]["TryOnResponse"];

export type TryOnAvailabilityResponse =
	components["schemas"]["TryOnAvailabilityResponse"];

export type CreateTryOnRequest = {
	productId: number | string;
	selectedColor: string;
	userImage: File;
	consentGiven: boolean;
	requestKey: string;
};

export const checkTryOnAvailability = async (
	productId: number | string,
	selectedColor: string,
) => {
	const response = await axiosClient.get<TryOnAvailabilityResponse>(
		"/api/ai/try-on/availability",
		{
			params: {
				productId,
				selectedColor,
			},
		},
	);

	return response.data;
};

export const createTryOn = async (request: CreateTryOnRequest) => {
	const formData = new FormData();

	formData.append("ProductId", String(request.productId));
	formData.append("SelectedColor", request.selectedColor);
	formData.append("UserImage", request.userImage);
	formData.append("ConsentGiven", String(request.consentGiven));
	formData.append("RequestKey", request.requestKey);

	const response = await axiosClient.post<TryOnResponse>(
		"/api/ai/try-on",
		formData,
		{
			timeout: 360000,
		},
	);

	return response.data;
};

export const getTryOnById = async (id: number | string) => {
	const response = await axiosClient.get<TryOnResponse>(`/api/ai/try-on/${id}`);

	return response.data;
};

export const getTryOnImage = async (id: number | string) => {
	const response = await axiosClient.get<Blob>(
		`/api/ai/try-on/${id}/images/output`,
		{
			responseType: "blob",
			headers: {
				Accept: "image/*",
			},
		},
	);

	return response.data;
};
