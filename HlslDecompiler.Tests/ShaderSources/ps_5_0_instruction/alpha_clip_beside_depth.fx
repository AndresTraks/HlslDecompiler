cbuffer C : register(b0)
{
	float nearZ;
	float farZ;
	float alphaRef;
};

SamplerState s;
Texture2D<float> depthTex;
Texture2D color;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

struct PS_OUT
{
	float4 sv_target : SV_Target;
	float sv_depth : SV_Depth;
};

PS_OUT main(PS_IN i)
{
	PS_OUT o;

	int4 r0;
	float r1;
	r0 = asint(color.Sample(s, i.texcoord.xy));
	r1 = asfloat(r0.w) + -(alphaRef);
	o.sv_target = asfloat(r0);
	r0.x = (r1.x < 0) ? -1 : 0;
	if (r0.x != 0) discard;
	r0.x = asint(depthTex.Sample(s, i.texcoord.xy).x);
	r0.y = asint(-(nearZ) + farZ);
	r0.x = asint(-(asfloat(r0.x)) * asfloat(r0.y) + farZ);
	r0.y = asint(farZ * nearZ);
	r0.x = asint(asfloat(r0.y) / asfloat(r0.x));
	o.sv_depth = asfloat(r0.x) / farZ;

	return o;
}
