int n : register(i0);
float4 k[8];

float4 main(float4 position : POSITION) : POSITION
{
	float3 t0 = position.yzw;
	float2 t1 = position.x;
	[loop]
	for (int i = 0; i < n; i++) {
		t0 = t0 + position.x * k[i].yzw;
		t1 = t1.x + position.x * k[i].x;
	}
	return float4(t1.y, t0);
}
