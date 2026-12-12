float3 lightDirection;
float3 viewPosition;

struct PS_IN
{
	float3 normal : NORMAL;
	float3 texcoord : TEXCOORD;
	float3 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float3 r1;
	r0.xyz = viewPosition.xyz + -i.texcoord.xyz;
	r0.x = dot(-r0.xyz, i.normal.xyz);
	r0.y = dot(i.normal.xyz, i.normal.xyz);
	r0.y = rsqrt(r0.y);
	r1 = r0.yyy * i.normal.xyz;
	r1 = r1.xyz * -2;
	r0.xzw = (r0.xxx >= 0) ? r1.xyz : -0;
	r0.xyz = i.normal.xyz * r0.yyy + r0.xzw;
	r0.x = saturate(dot(r0.xyz, -lightDirection.xyz));
	o.xyz = r0.xxx * i.color.xyz;
	o.w = 1;

	return o;
}
