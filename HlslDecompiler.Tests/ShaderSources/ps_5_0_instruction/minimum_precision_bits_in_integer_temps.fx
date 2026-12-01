cbuffer Angles : register(b0)
{
	min16float limit;
};

float2 main(min16float a : A) : SV_Target
{
	float2 o;

	int4 r0;
	r0.x = asint((float)((float)(abs(a)) * -0.0187292993 + 0.0742610022));
	r0.x = asint((float)(asfloat(r0.x) * (float)(abs(a)) + -0.212114394));
	r0.x = asint((float)(asfloat(r0.x) * (float)(abs(a)) + 1.57072878));
	r0.y = asint((float)((float)(-(abs(a))) + 1));
	r0.y = asint(sqrt(asfloat(r0.y)));
	r0.z = asint(asfloat(r0.y) * asfloat(r0.x));
	r0.z = asint(asfloat(r0.z) * -2 + 3.14159274);
	r0.w = (a < -(a)) ? -1 : 0;
	r0.z = r0.w & r0.z;
	o.x = asfloat(r0.x) * asfloat(r0.y) + asfloat(r0.z);
	r0.x = asint((float)(abs(limit) * -0.0187292993 + 0.0742610022));
	r0.x = asint((float)(asfloat(r0.x) * abs(limit) + -0.212114394));
	r0.x = asint((float)(asfloat(r0.x) * abs(limit) + 1.57072878));
	r0.y = asint((float)(-(abs(limit)) + 1));
	r0.y = asint(sqrt(asfloat(r0.y)));
	r0.z = asint(asfloat(r0.y) * asfloat(r0.x));
	r0.z = asint(asfloat(r0.z) * -2 + 3.14159274);
	r0.w = (limit < -(limit)) ? -1 : 0;
	r0.z = r0.w & r0.z;
	o.y = asfloat(r0.x) * asfloat(r0.y) + asfloat(r0.z);

	return o;
}
