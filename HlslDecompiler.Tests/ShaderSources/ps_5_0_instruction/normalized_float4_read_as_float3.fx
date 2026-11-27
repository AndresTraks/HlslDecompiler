SamplerState Linear;
Texture2D NormalHeight;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float3 r1;
	r0 = NormalHeight.Sample(Linear, i.texcoord.xy);
	r0 = r0 * float4(2, 2, 2, 2) + float4(-1, -1, -1, -1);
	r0.w = dot(r0, r0);
	r0.w = rsqrt(r0.w);
	r0.xyz = r0.www * r0.xyz;
	r0.w = dot(i.texcoord1.xyz, i.texcoord1.xyz);
	r0.w = rsqrt(r0.w);
	r1 = r0.www * i.texcoord1.xyz;
	o = saturate(dot(r0.xyz, r1.xyz));

	return o;
}
