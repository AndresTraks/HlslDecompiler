struct PS_IN
{
	min10float4 a : A;
	min16float2 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	precise float4 o;

	precise float4 r0;
	precise int4 r1;
	r0 = (float4)(i.a) + float4(2, 2, 2, 2);
	r0 = r0 * float4(3, 3, 3, 3);
	r0 = r0 + float4(2, 2, 2, 2);
	r1.x = asint((float)(dot((float2)(i.b.xy), float2(0.5, 0.25))));
	r0 = r0 + asfloat(r1.x);
	r1 = (i.a < float4(0, 0, 0, 0)) ? -1 : 0;
	r1 = r1 & int4(1065353216, 1065353216, 1065353216, 1065353216);
	o = r0 + asfloat(r1);

	return o;
}
