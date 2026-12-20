cbuffer c : register(b0)
{
	float4 v;
	float4 d;
};

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = texcoord / d;
	bool4 t1 = isinf(t0) || isnan(t0);
	float4 t2 = t1 ? v : t0;
	bool2 t3 = t1.xy || t1.zw;
	return float4(t3.x || t3.y, 1, t2.x + t2.y, max(t2.z, t2.w));
}
