cbuffer cb : register(b0)
{
	float4 arr[8];
	int n;
};

float4 main() : SV_Position
{
	float4 t0 = 0;
	for (int i = 0; i < n; i++) {
		t0 += arr[i & 7];
	}
	return t0;
}
