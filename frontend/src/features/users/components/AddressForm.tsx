import type { FormEvent } from "react";
import { Form, Button, Alert } from "react-bootstrap";
import { useMutation, useQueryClient } from "@tanstack/react-query";

import { createAddress, type UserAddressResponse } from "../api/addressApi";

import { getApiError } from "../../../shared/utils/getApiError";

type AddressFormProps = {
	onCreated: (address: UserAddressResponse) => void;
};

export const AddressForm = ({ onCreated }: AddressFormProps) => {
	const queryClient = useQueryClient();

	const mutation = useMutation({
		mutationFn: createAddress,
		onSuccess: async (address) => {
			await queryClient.invalidateQueries({
				queryKey: ["user-addresses"],
			});

			onCreated(address);
		},
	});

	const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
		event.preventDefault();

		const form = new FormData(event.currentTarget);

		mutation.mutate({
			receiverName: String(form.get("receiverName") ?? ""),
			receiverPhone: String(form.get("receiverPhone") ?? ""),
			province: String(form.get("province") ?? ""),
			ward: String(form.get("ward") ?? ""),
			addressLine: String(form.get("addressLine") ?? ""),
			isDefault: form.get("isDefault") === "on",
		});
	};

	return (
		<Form onSubmit={handleSubmit}>
			{mutation.isError && (
				<Alert variant="danger">{getApiError(mutation.error)}</Alert>
			)}

			<Form.Group className="mb-3">
				<Form.Label>Họ tên người nhận</Form.Label>
				<Form.Control name="receiverName" maxLength={150} required />
			</Form.Group>

			<Form.Group className="mb-3">
				<Form.Label>Số điện thoại</Form.Label>
				<Form.Control
					name="receiverPhone"
					type="tel"
					pattern="0[0-9]{9}"
					required
				/>
			</Form.Group>

			<Form.Group className="mb-3">
				<Form.Label>Tỉnh / Thành phố</Form.Label>
				<Form.Control name="province" maxLength={100} required />
			</Form.Group>

			<Form.Group className="mb-3">
				<Form.Label>Phường / Xã</Form.Label>
				<Form.Control name="ward" maxLength={100} required />
			</Form.Group>

			<Form.Group className="mb-3">
				<Form.Label>Địa chỉ cụ thể</Form.Label>
				<Form.Control name="addressLine" maxLength={255} required />
			</Form.Group>

			<Form.Check
				name="isDefault"
				label="Đặt làm địa chỉ mặc định"
				className="mb-3"
			/>

			<Button
				type="submit"
				className="checkout-submit"
				disabled={mutation.isPending}
			>
				{mutation.isPending ? "Đang lưu..." : "Lưu địa chỉ"}
			</Button>
		</Form>
	);
};
