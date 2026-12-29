float scale;

SamplerState s;
Texture2D height;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = height.Sample(s, i.texcoord).x;
	float t1 = t0 * scale;
	float3 t2 = i.texcoord1 + float3(0, t1, 0);
	float3 t3 = ddx_fine(t2);
	float3 t4 = ddy_fine(t2);
	float3 t5 = normalize(cross(t4, t3));
	return float4(0.5 * t5 + 0.5, fwidth(t1));
}
