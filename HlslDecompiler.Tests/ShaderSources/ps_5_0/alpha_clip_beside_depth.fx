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

	float4 t0 = color.Sample(s, i.texcoord);
	float t1 = t0.w - alphaRef;
	o.sv_target = t0;
	clip(t1);
	float t2 = depthTex.Sample(s, i.texcoord).x;
	o.sv_depth = farZ * nearZ / (-t2 * (farZ - nearZ) + farZ) / farZ;

	return o;
}
