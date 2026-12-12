float time;
float2 frequency;
float4 tint;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 color : COLOR;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xy = 12 * i.texcoord.yx;
	r0.w = 0.5;
	r0.xy = time.xx * -r0.ww + r0.xy;
	r0.xy = r0.xy * 0.15915494 + 0.5;
	r0.xy = frac(r0.xy);
	r0.xy = r0.xy * 6.2831855 + -3.1415927;
	r0.xy = r0.xy * r0.xy;
	r0.zw = r0.xy * -2.523985E-07 + 2.47609E-05;
	r0.zw = r0.xy * r0.zw + -0.0013888397;
	r0.zw = r0.xy * r0.zw + 0.04166664;
	r0.zw = r0.xy * r0.zw + -0.5;
	r0.xy = r0.xy * r0.zw + 1;
	r1.x = time.x;
	r0.zw = i.texcoord.xy * frequency.xy + r1.xx;
	r0.zw = r0.zw * 0.15915494 + 0.25;
	r0.zw = frac(r0.zw);
	r0.zw = r0.zw * 6.2831855 + -3.1415927;
	r0.zw = r0.zw * r0.zw;
	r1.xy = r0.zw * -2.523985E-07 + 2.47609E-05;
	r1.xy = r0.zw * r1.xy + -0.0013888397;
	r1.xy = r0.zw * r1.xy + 0.04166664;
	r1.xy = r0.zw * r1.xy + -0.5;
	r0.zw = r0.zw * r1.xy + 1;
	r0.x = dot(r0.zw, r0.xy) + 0;
	r0.x = r0.x * 0.25 + 0.5;
	r1 = i.texcoord.xyxy * 0.11140846 + float4(0.25, 0.25, 0.5, 0.5);
	r1 = frac(r1);
	r1 = r1 * 6.2831855 + -3.1415927;
	r1 = r1 * r1;
	r2 = r1 * -2.523985E-07 + 2.47609E-05;
	r2 = r1 * r2 + -0.0013888397;
	r2 = r1 * r2 + 0.04166664;
	r2 = r1 * r2 + -0.5;
	r1 = r1 * r2 + 1;
	r2.x = 1 / r1.z;
	r2.y = 1 / r1.w;
	r0.yz = r1.xy * r2.xy;
	r1.xyz = r0.yyy * tint.xyz;
	o.w = saturate(r0.z);
	o.xyz = i.color.xyz * r0.xxx + r1.xyz;

	return o;
}
