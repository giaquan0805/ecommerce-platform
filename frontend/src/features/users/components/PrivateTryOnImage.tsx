import { useEffect, useState } from "react";
import { Spinner } from "react-bootstrap";
import { tryOnHistoryApi } from "../api/tryOnHistoryApi";

interface PrivateTryOnImageProps {
	url: string;
	alt: string;
}

export const PrivateTryOnImage = ({ url, alt }: PrivateTryOnImageProps) => {
	const [imageSrc, setImageSrc] = useState<string>();
	const [isError, setIsError] = useState(false);

	useEffect(() => {
		const controller = new AbortController();
		let objectUrl: string | undefined;

		const loadImage = async () => {
			try {
				const blob = await tryOnHistoryApi.getImage(url, controller.signal);

				if (controller.signal.aborted) {
					return;
				}

				objectUrl = URL.createObjectURL(blob);
				setImageSrc(objectUrl);
			} catch {
				if (!controller.signal.aborted) {
					setIsError(true);
				}
			}
		};

		void loadImage();

		return () => {
			controller.abort();

			if (objectUrl) {
				URL.revokeObjectURL(objectUrl);
			}
		};
	}, [url]);

	if (isError) {
		return (
			<div className="text-secondary text-center py-4">
				Ảnh không khả dụng hoặc đã hết hạn.
			</div>
		);
	}

	if (!imageSrc) {
		return (
			<div className="text-center py-4">
				<Spinner animation="border" size="sm" />
			</div>
		);
	}

	return (
		<img
			src={imageSrc}
			alt={alt}
			className="img-fluid rounded border w-100"
			style={{
				maxHeight: 450,
				objectFit: "contain",
			}}
		/>
	);
};
