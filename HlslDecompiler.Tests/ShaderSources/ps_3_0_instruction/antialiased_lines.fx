float lineWidth;
float4 color;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float2 r1;
	r0.xy = -0.5 + i.texcoord.xy;
	r0.xy = frac(r0.xy);
	r0.xy = r0.xy + -0.5;
	r0.zw = ddx(i.texcoord.xy);
	r1 = ddy(i.texcoord.xy);
	r0.zw = abs(r0.zw) + abs(r1.xy);
	r1.x = 1 / r0.z;
	r1.y = 1 / r0.w;
	r0.xy = abs(r0.xy) * r1.xy;
	r1.x = min(r0.y, r0.x);
	r0.x = saturate(r1.x + -lineWidth.x);
	r0.x = -r0.x + 1;
	o.xyz = r0.xxx * color.xyz;
	r0.x = ddx(i.texcoord1.x);
	r0.y = ddy(i.texcoord1.x);
	r0.x = abs(r0.y) + abs(r0.x);
	r0.y = r0.x + r0.x;
	r0.x = r0.x + i.texcoord1.x;
	r0.y = 1 / r0.y;
	r0.x = saturate(r0.y * r0.x);
	r0.y = r0.x * -2 + 3;
	r0.x = r0.x * r0.x;
	r0.x = r0.x * r0.y;
	o.w = r0.x * color.w;

	return o;
}
