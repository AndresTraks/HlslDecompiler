cbuffer Light : register(b0)
{
	float3 direction;
	float ambient;
};

SamplerState aniso;
Texture2D albedo;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float3 r1;
	r0 = albedo.Sample(aniso, i.texcoord.xy);
	r1.x = dot(i.normal.xyz, i.normal.xyz);
	r1.x = rsqrt(r1.x);
	r1 = r1.xxx * i.normal.xyz;
	r1.x = saturate(dot(r1.xyz, -(direction.xyz)));
	r1.x = r1.x + ambient;
	o.xyz = r0.xyz * r1.xxx;
	o.w = r0.w;

	return o;
}
