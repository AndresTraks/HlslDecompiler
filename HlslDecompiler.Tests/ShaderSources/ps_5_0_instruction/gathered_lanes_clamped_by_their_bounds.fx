cbuffer C : register(b0)
{
	float2 texel;
	float sharpness;
};

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float3 r1;
	float4 r2;
	float4 r3;
	float3 r4;
	float3 r5;
	float3 r6;
	r0 = tex.Gather(s, texcoord.xy).wxyz;
	r1.x = r0.y;
	r2 = tex.GatherGreen(s, texcoord.xy);
	r1.y = r2.x;
	r3 = tex.GatherBlue(s, texcoord.xy);
	r1.z = r3.x;
	r4.x = r0.z;
	r4.y = r2.y;
	r4.z = r3.y;
	r5 = min(r1.xyz, r4.xyz);
	r1 = max(r1.xyz, r4.xyz);
	r4.x = r0.w;
	r4.y = r2.z;
	r4.z = r3.z;
	r6.x = dot(r0.yzwx, float4(0.25, 0.25, 0.25, 0.25));
	r0.y = r2.w;
	r6.y = dot(r2, float4(0.25, 0.25, 0.25, 0.25));
	r0.z = r3.w;
	r6.z = dot(r3, float4(0.25, 0.25, 0.25, 0.25));
	r2.xyz = min(r0.xyz, r4.xyz);
	r0.xyz = max(r0.xyz, r4.xyz);
	r0.xyz = max(r0.xyz, r1.xyz);
	r1 = min(r2.xyz, r5.xyz);
	r2.xyz = tex.Sample(s, texcoord.xy).xyz;
	r3.xyz = -(r6.xyz) + r2.xyz;
	r2.xyz = r3.xyz * sharpness + r2.xyz;
	r1 = max(r1.xyz, r2.xyz);
	o.xyz = min(r0.xyz, r1.xyz);
	o.w = 1;

	return o;
}
