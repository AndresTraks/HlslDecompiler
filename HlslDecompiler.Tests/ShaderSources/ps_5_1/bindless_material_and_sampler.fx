SamplerState samplers[] : register(s0, space3);
Texture2D overlay : register(t2);
Texture2D materials[] : register(t4);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	nointerpolation uint2 ids : IDS;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = materials[0].Sample(samplers[1], i.texcoord);
	float4 t1 = materials[NonUniformResourceIndex(i.ids.x)].Sample(samplers[NonUniformResourceIndex(i.ids.y)], i.texcoord);
	float4 t2 = overlay.Sample(samplers[0], i.texcoord);
	return t1 + t2 + t0;
}
