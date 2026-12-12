float4 tint;

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float4 color : COLOR;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = any(max(i.texcoord1, 0)) ? 1.0 : 0.5;
	return float4(t0 * (any(max(i.texcoord, 0)) ? max(i.texcoord, 0) * (i.color.xyz * tint.xyz) : i.color.xyz * tint.xyz), all(saturate(i.color.xyz)) ? i.color.w : 0);
}
