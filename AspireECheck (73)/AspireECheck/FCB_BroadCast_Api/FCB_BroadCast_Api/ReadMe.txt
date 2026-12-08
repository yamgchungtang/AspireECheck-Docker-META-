To add Redis as a Windows Service :
Open your Command Prompt.
From your Redis folder (ex: C:\Program Files\Redis\) run the command: redis-server — service-install

or .\redis-server --service-install

3. Done! You must make sure that the service is started.

Note: If this command doesn’t start the service simply use : redis-server — service-install redis.windows.conf — loglevel verbose in the redis directory as above.