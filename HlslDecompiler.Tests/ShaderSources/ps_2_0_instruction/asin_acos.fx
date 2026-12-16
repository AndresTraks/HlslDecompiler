float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.w = abs(texcoord.x);
	r0.x = r0.w * -0.0187293 + 0.074261;
	r0.x = r0.x * r0.w + -0.2121144;
	r0.x = r0.x * r0.w + 1.5707288;
	r0.y = -r0.w + 1;
	r0.y = rsqrt(r0.y);
	r0.y = 1 / r0.y;
	r0.x = r0.y * r0.x;
	r0.y = r0.x * -2 + 3.1415927;
	r0.z = (texcoord.x >= 0) ? 0 : 1;
	r0.x = r0.y * r0.z + r0.x;
	r0.x = -r0.x + 1.5707964;
	r1.w = abs(texcoord.z);
	r1.x = r1.w * -0.0187293 + 0.074261;
	r1.x = r1.x * r1.w + -0.2121144;
	r1.x = r1.x * r1.w + 1.5707288;
	r1.y = -r1.w + 1;
	r1.y = rsqrt(r1.y);
	r1.y = 1 / r1.y;
	r1.x = r1.y * r1.x;
	r1.y = r1.x * -2 + 3.1415927;
	r1.z = (texcoord.z >= 0) ? 0 : 1;
	r1.x = r1.y * r1.z + r1.x;
	r0.z = -r1.x + 1.5707964;
	r1.x = abs(texcoord.y);
	r1.y = r1.x * -0.0187293 + 0.074261;
	r1.y = r1.y * r1.x + -0.2121144;
	r1.y = r1.y * r1.x + 1.5707288;
	r1.x = -r1.x + 1;
	r1.x = rsqrt(r1.x);
	r1.x = 1 / r1.x;
	r1.x = r1.x * r1.y;
	r1.y = r1.x * -2 + 3.1415927;
	r1.z = (texcoord.y >= 0) ? 0 : 1;
	r0.y = r1.y * r1.z + r1.x;
	r1.x = abs(texcoord.w);
	r1.y = r1.x * -0.0187293 + 0.074261;
	r1.y = r1.y * r1.x + -0.2121144;
	r1.y = r1.y * r1.x + 1.5707288;
	r1.x = -r1.x + 1;
	r1.x = rsqrt(r1.x);
	r1.x = 1 / r1.x;
	r1.x = r1.x * r1.y;
	r1.y = r1.x * -2 + 3.1415927;
	r1.z = (texcoord.w >= 0) ? 0 : 1;
	r0.w = r1.y * r1.z + r1.x;
	o = r0;

	return o;
}
