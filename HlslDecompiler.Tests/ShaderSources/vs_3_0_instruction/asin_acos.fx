float4 main(float4 texcoord : TEXCOORD) : POSITION
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0 = 1 + -abs(texcoord);
	r0.x = rsqrt(r0.x);
	r0.x = 1 / r0.x;
	r1 = abs(texcoord) * -0.0187293 + 0.074261;
	r1 = r1 * abs(texcoord) + -0.2121144;
	r1 = r1 * abs(texcoord) + 1.5707288;
	r0.x = r0.x * r1.x;
	r1.x = r0.x * -2 + 3.1415927;
	r2 = (texcoord < -texcoord) ? 1 : 0;
	r0.x = r1.x * r2.x + r0.x;
	o.x = -r0.x + 1.5707964;
	r0.x = rsqrt(r0.y);
	r0.x = 1 / r0.x;
	r0.x = r0.x * r1.y;
	r0.y = r0.x * -2 + 3.1415927;
	o.y = r0.y * r2.y + r0.x;
	r0.x = rsqrt(r0.z);
	r0.y = rsqrt(r0.w);
	r0.y = 1 / r0.y;
	r0.x = 1 / r0.x;
	r0.xy = r0.xy * r1.zw;
	r0.z = r0.x * -2 + 3.1415927;
	r0.x = r0.z * r2.z + r0.x;
	o.z = -r0.x + 1.5707964;
	r0.x = r0.y * -2 + 3.1415927;
	o.w = r0.x * r2.w + r0.y;

	return o;
}
