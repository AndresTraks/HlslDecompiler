cbuffer C : register(b0)
{
	float2 center;
	float strength;
	float vignette;
};

SamplerState s;
Texture2D src;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.y = src.Sample(s, i.texcoord.xy).y;
	r1.xy = i.texcoord.xy + -(center.xy);
	r1.zw = r1.xy * strength + i.texcoord.xy;
	r0.x = src.Sample(s, r1.zw).x;
	r1.zw = -(r1.xy) * strength + i.texcoord.xy;
	r0.w = dot(r1.xy, r1.xy);
	r0.w = -(r0.w) * vignette + 1;
	r0.z = src.Sample(s, r1.zw).z;
	o.xyz = r0.www * r0.xyz;
	o.w = 1;

	return o;
}
