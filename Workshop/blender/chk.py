"""chk.py <mu> <cfg>: every transform and clip named in the config must be in the model"""
import sys,re; mu=open(sys.argv[1],'rb').read(); c=open(sys.argv[2]).read(); miss=[]
K='wheelColliderTransformName|wheelTransformName|suspensionTransformName|caliperTransformName|animationTrfName|animationStateName|deployTargetTransformName|animationName|deployAnimName|deployTransformName|transformName|ejectTransformName|cameraTransformName|eyeHolderTransformName|thrustVectorTransformName|gimbalTransformName|intakeTransformName'
for k,v in sorted(set(re.findall(r'\b('+K+r') = (\S+)',c))):
    n=v.encode(); ok=bytes([len(n)])+n in mu; ok or miss.append((k,v))
print(sys.argv[1],'missing:',miss,'| names checked',len(set(re.findall(r'\b('+K+r') = (\S+)',c))))
