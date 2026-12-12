float4 tint;

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float4 color : COLOR;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float3 r1;
	r0.xyz = saturate(i.color.xyz);
	r0.x = r0.y * r0.x;
	r0.x = r0.z * r0.x;
	o.w = (-r0.x >= 0) ? 0 : i.color.w;
	r0.xyz = max(i.texcoord.xyz, 0);
	r0.w = dot(r0.xyz, r0.xyz);
	r1 = tint.xyz * i.color.xyz;
	r0.xyz = r0.xyz * r1.xyz;
	r0.xyz = (-r0.www >= 0) ? r1.xyz : r0.xyz;
	r1.xy = max(i.texcoord1.xy, 0);
	r0.w = dot(r1.xy, r1.xy) + 0;
	r0.w = (-r0.w >= 0) ? 0.5 : 1;
	o.xyz = r0.www * r0.xyz;

	return o;
}
