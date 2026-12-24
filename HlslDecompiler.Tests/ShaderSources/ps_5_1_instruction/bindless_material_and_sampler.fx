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
	float4 o;

	int4 r0;
	float4 r1;
	r0.xy = i.ids.xy;
	r0 = asint(materials[NonUniformResourceIndex(r0.x)].Sample(samplers[NonUniformResourceIndex(r0.y)], i.texcoord.xy));
	r1 = overlay.Sample(samplers[0], i.texcoord.xy);
	r0 = asint(asfloat(r0) + r1);
	r1 = materials[0].Sample(samplers[1], i.texcoord.xy);
	o = asfloat(r0) + r1;

	return o;
}
