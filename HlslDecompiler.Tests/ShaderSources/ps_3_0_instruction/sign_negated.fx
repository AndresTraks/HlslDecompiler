float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = (texcoord >= 0) ? 0 : 1;
	r1 = (-texcoord >= 0) ? -0 : -1;
	r0 = r0 + r1;
	o = r0 + texcoord;

	return o;
}
