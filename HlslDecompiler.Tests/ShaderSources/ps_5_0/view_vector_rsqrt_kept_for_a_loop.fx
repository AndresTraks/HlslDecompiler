cbuffer Frame : register(b0)
{
	float3 cameraPos;
	uint count;
	float3 lp[4];
};

struct PS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t4 = 0;
	float3 t1 = normalize(i.normal);
	float3 t0 = cameraPos - i.position;
	float t3 = rsqrt(dot(t0, t0));
	float3 t2 = t0 * t3;
	float t5 = saturate(dot(t1, t2));
	for (uint t6 = 0; t6 < count; t6 = t6 + 1) {
		float3 t7 = lp[t6] - i.position;
		float t8 = length(t7);
		float3 t9 = t2 + t7 / t8;
		float3 t10 = normalize(t9);
		float t11 = saturate(dot(t1, t10)) * saturate(dot(t2, t10)) * t5;
		t4 = t4 + t8 * t11;
	}
	return float4(t4, 1);
}
