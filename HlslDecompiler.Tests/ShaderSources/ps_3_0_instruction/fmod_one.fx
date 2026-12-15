float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	r0 = 1.4285715 * texcoord;
	r0 = frac(abs(r0));
	o = (texcoord >= 0) ? r0 : -r0;

	return o;
}
